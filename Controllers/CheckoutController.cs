using AltheaStore.Data;
using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

public class CheckoutController : Controller
{
    private readonly AppDbContext _db;
    private readonly CartService _cart;

    public CheckoutController(AppDbContext db, CartService cart)
    {
        _db = db;
        _cart = cart;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cart.GetCartAsync(_db);
        if (cart.Lines.Count == 0) return RedirectToAction("Index", "Cart");
        return View(new CheckoutViewModel { Cart = cart });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        var cart = await _cart.GetCartAsync(_db);
        model.Cart = cart;

        if (cart.Lines.Count == 0)
        {
            TempData["Toast"] = "Your bag is empty.";
            return RedirectToAction("Index", "Cart");
        }

        foreach (var line in cart.Lines.Where(l => l.Quantity > l.Product.Stock))
        {
            ModelState.AddModelError("", $"Only {line.Product.Stock} left of {line.Product.Name}.");
        }

        if (!ModelState.IsValid) return View(model);

        var ids = cart.Lines.Select(l => l.Product.Id).ToList();
        var products = await _db.Products.Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var order = new Order
        {
            OrderNumber = await GenerateOrderNumberAsync(),
            CustomerName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone.Trim(),
            Address = model.Address.Trim(),
            City = model.City.Trim(),
            PostalCode = model.PostalCode?.Trim(),
            Country = model.Country.Trim(),
            Notes = model.Notes?.Trim(),
            Subtotal = cart.Subtotal,
            Shipping = cart.Shipping,
            Total = cart.Total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var line in cart.Lines)
        {
            if (!products.TryGetValue(line.Product.Id, out var product)) continue;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = line.Quantity
            });

            product.Stock = Math.Max(0, product.Stock - line.Quantity);
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        _cart.Clear();

        return RedirectToAction(nameof(Confirmation), new { orderNumber = order.OrderNumber });
    }

    [HttpGet("/order/{orderNumber}")]
    public async Task<IActionResult> Confirmation(string orderNumber)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        if (order is null) return NotFound();
        return View(order);
    }

    private async Task<string> GenerateOrderNumberAsync()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var number = $"ALT-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 10000)}";
            if (!await _db.Orders.AnyAsync(o => o.OrderNumber == number)) return number;
        }

        return $"ALT-{DateTime.UtcNow:yyMMddHHmmss}";
    }
}
