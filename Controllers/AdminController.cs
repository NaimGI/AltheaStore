using System.Security.Claims;
using AltheaStore.Data;
using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AdminController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [AllowAnonymous]
    [HttpGet("/admin/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Index));
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost("/admin/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _db.AdminUsers.FirstOrDefaultAsync(u => u.Username == model.Username.Trim());
        var hasher = new PasswordHasher<AdminUser>();

        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Invalid username or password.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        TempData["Toast"] = "Welcome back.";
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private const int OrdersPageSize = 5;

    [HttpGet("/admin")]
    public async Task<IActionResult> Index(OrderStatus? status, int page = 1)
    {
        var allOrders = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .ToListAsync();

        var filtered = allOrders
            .Where(o => status is null || o.Status == status)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        var filteredCount = filtered.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(filteredCount / (double)OrdersPageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new AdminOrdersViewModel
        {
            Orders = filtered.Skip((page - 1) * OrdersPageSize).Take(OrdersPageSize).ToList(),
            Filter = status,
            Page = page,
            PageSize = OrdersPageSize,
            FilteredCount = filteredCount,
            TotalPages = totalPages,
            PendingCount = allOrders.Count(o => o.Status == OrderStatus.Pending),
            ConfirmedCount = allOrders.Count(o => o.Status == OrderStatus.Confirmed),
            RejectedCount = allOrders.Count(o => o.Status == OrderStatus.Rejected),
            OrdersToday = allOrders.Count(o => o.CreatedAt.Date == DateTime.UtcNow.Date),
            Revenue = allOrders.Where(o => o.Status == OrderStatus.Confirmed).Sum(o => o.Total)
        });
    }

    [HttpGet("/admin/orders/{id:int}")]
    public async Task<IActionResult> Order(int id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost("/admin/orders/{id:int}/confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (order.Status == OrderStatus.Pending)
        {
            order.Status = OrderStatus.Confirmed;
            order.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            // Confirmed orders are handed off directly to the Flash Drop expeditor portal.
            var flashDropUrl = StoreSettings.FlashDropUrl(_config);
            TempData["Toast"] = $"Order {order.OrderNumber} confirmed. Opening Flash Drop for delivery…";
            return Redirect(flashDropUrl);
        }

        TempData["Toast"] = $"Order {order.OrderNumber} is already {order.Status.ToString().ToLowerInvariant()}.";
        return RedirectToAction(nameof(Order), new { id });
    }

    [HttpPost("/admin/orders/{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? note)
    {
        var order = await _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (order.Status == OrderStatus.Pending)
        {
            var trimmedNote = note?.Trim();
            if (trimmedNote is { Length: > 400 }) trimmedNote = trimmedNote[..400];

            order.Status = OrderStatus.Rejected;
            order.AdminNote = string.IsNullOrWhiteSpace(trimmedNote) ? "Rejected by admin." : trimmedNote;
            order.UpdatedAt = DateTime.UtcNow;

            // Return reserved stock to the catalogue.
            var ids = order.Items.Select(i => i.ProductId).ToList();
            var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
            foreach (var item in order.Items)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product is not null) product.Stock += item.Quantity;
            }

            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Order {order.OrderNumber} rejected and stock restored.";
        }
        else
        {
            TempData["Toast"] = $"Order {order.OrderNumber} is already {order.Status.ToString().ToLowerInvariant()}.";
        }

        return RedirectToAction(nameof(Order), new { id });
    }
}
