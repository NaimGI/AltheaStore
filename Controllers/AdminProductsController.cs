using AltheaStore.Data;
using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/products")]
public class AdminProductsController : Controller
{
    private const string DefaultImageUrl = "/images/products/relief-cream-345.jpg";
    private const string ProductFormView = "~/Views/Admin/ProductForm.cshtml";
    private const int ProductsPageSize = 8;

    private readonly AppDbContext _db;
    private readonly UploadStorage _storage;

    public AdminProductsController(AppDbContext db, UploadStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        q = (q ?? "").Trim();
        if (q.Length > 80) q = q[..80];

        var all = await _db.Products.AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync();

        var filtered = q.Length == 0
            ? all
            : all.Where(p =>
                    p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.Category.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.Slug.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();

        var filteredCount = filtered.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(filteredCount / (double)ProductsPageSize));
        page = Math.Clamp(page, 1, totalPages);

        PrepareView("Products", "products");
        return View("~/Views/Admin/Products.cshtml", new AdminProductsViewModel
        {
            Products = filtered.Skip((page - 1) * ProductsPageSize).Take(ProductsPageSize).ToList(),
            Query = q,
            Page = page,
            PageSize = ProductsPageSize,
            FilteredCount = filteredCount,
            TotalPages = totalPages,
            TotalCount = all.Count,
            OutOfStockCount = all.Count(p => p.Stock <= 0),
            LowStockCount = all.Count(p => p.Stock > 0 && p.Stock <= 15),
            InventoryValue = all.Sum(p => p.Price * p.Stock)
        });
    }

    [HttpGet("new")]
    public async Task<IActionResult> New()
    {
        PrepareView("Add product", "products");
        await LoadCategoriesAsync();
        return View(ProductFormView, new ProductFormModel());
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 16L * 1024 * 1024)]
    [RequestSizeLimit(16L * 1024 * 1024)]
    public async Task<IActionResult> New([FromForm] ProductFormModel model)
    {
        PrepareView("Add product", "products");
        await LoadCategoriesAsync();
        return await SaveAsync(model, existing: null);
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        PrepareView("Edit product", "products");
        await LoadCategoriesAsync();
        return View(ProductFormView, ToForm(product));
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 16L * 1024 * 1024)]
    [RequestSizeLimit(16L * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, [FromForm] ProductFormModel model)
    {
        PrepareView("Edit product", "products");
        await LoadCategoriesAsync();

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        model.Id = product.Id;
        return await SaveAsync(model, product);
    }

    [HttpPost("{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        var imageUrl = product.ImageUrl;
        var name = product.Name;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        await DeleteIfUnusedAsync(imageUrl);

        TempData["Toast"] = $"{name} deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(ProductFormModel model, Product? existing)
    {
        var slug = (model.Slug ?? "").Trim().ToLowerInvariant();
        model.Slug = slug;
        model.Name = (model.Name ?? "").Trim();
        model.Category = (model.Category ?? "").Trim();

        if (!ModelState.IsValid)
        {
            RestoreImageState(model, existing);
            return View(ProductFormView, model);
        }

        if (model.CompareAtPrice.HasValue && model.Price.HasValue && model.CompareAtPrice.Value <= model.Price.Value)
        {
            ModelState.AddModelError(nameof(model.CompareAtPrice),
                "Compare-at price must be higher than the price. Leave it empty when there is no discount.");
        }

        var duplicateSlug = await _db.Products.AsNoTracking()
            .AnyAsync(p => p.Slug == slug && p.Id != model.Id);
        if (duplicateSlug)
        {
            ModelState.AddModelError(nameof(model.Slug), "Another product already uses this slug.");
        }

        string? imageUrl = null;
        string? uploadedUrl = null;

        if (model.ImageFile is { Length: > 0 })
        {
            var upload = await _storage.SaveImageAsync(model.ImageFile);
            if (!upload.Ok || upload.Url is null)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.Error ?? "The image could not be uploaded.");
            }
            else
            {
                uploadedUrl = upload.Url;
                imageUrl = upload.Url;
            }
        }
        else if (model.RemoveImage)
        {
            // Explicit reset wins over the URL field so the checkbox works with a prefilled form.
            imageUrl = DefaultImageUrl;
        }
        else
        {
            var rawUrl = (model.ImageUrl ?? "").Trim();
            if (rawUrl.Length > 0)
            {
                if (IsAllowedImageUrl(rawUrl))
                    imageUrl = rawUrl;
                else
                    ModelState.AddModelError(nameof(model.ImageUrl),
                        "Enter a valid image URL starting with /, http:// or https://.");
            }

            if (imageUrl is null && rawUrl.Length == 0 && !ModelState.HasError(nameof(model.ImageUrl)) && existing is not null)
            {
                imageUrl = string.IsNullOrWhiteSpace(existing.ImageUrl) ? DefaultImageUrl : existing.ImageUrl;
            }
        }

        if (existing is null && string.IsNullOrWhiteSpace(imageUrl) && !(model.ImageFile is { Length: > 0 }))
        {
            ModelState.AddModelError(nameof(model.ImageFile), "Upload a product image or paste an image URL.");
        }

        if (!ModelState.IsValid)
        {
            if (uploadedUrl is not null) _storage.Delete(uploadedUrl);
            RestoreImageState(model, existing);
            return View(ProductFormView, model);
        }

        var price = decimal.Round(model.Price!.Value, 2, MidpointRounding.AwayFromZero);
        var compareAt = model.CompareAtPrice.HasValue
            ? decimal.Round(model.CompareAtPrice.Value, 2, MidpointRounding.AwayFromZero)
            : (decimal?)null;
        var badge = string.IsNullOrWhiteSpace(model.Badge) ? null : model.Badge.Trim();
        string? previousImage = null;

        if (existing is null)
        {
            var product = new Product
            {
                Name = model.Name,
                Slug = slug,
                Category = model.Category,
                ShortDescription = (model.ShortDescription ?? "").Trim(),
                Description = (model.Description ?? "").Trim(),
                Price = price,
                CompareAtPrice = compareAt,
                ImageUrl = imageUrl!,
                Rating = Math.Clamp(model.Rating, 0, 5),
                ReviewCount = Math.Max(0, model.ReviewCount),
                Badge = badge,
                IsBestSeller = model.IsBestSeller,
                Stock = Math.Max(0, model.Stock),
                CreatedAt = DateTime.UtcNow
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            TempData["Toast"] = $"{product.Name} added to the catalogue.";
        }
        else
        {
            previousImage = existing.ImageUrl;
            existing.Name = model.Name;
            existing.Slug = slug;
            existing.Category = model.Category;
            existing.ShortDescription = (model.ShortDescription ?? "").Trim();
            existing.Description = (model.Description ?? "").Trim();
            existing.Price = price;
            existing.CompareAtPrice = compareAt;
            existing.ImageUrl = imageUrl!;
            existing.Rating = Math.Clamp(model.Rating, 0, 5);
            existing.ReviewCount = Math.Max(0, model.ReviewCount);
            existing.Badge = badge;
            existing.IsBestSeller = model.IsBestSeller;
            existing.Stock = Math.Max(0, model.Stock);
            await _db.SaveChangesAsync();

            if (!string.Equals(previousImage, imageUrl, StringComparison.Ordinal))
                await DeleteIfUnusedAsync(previousImage);

            TempData["Toast"] = $"{existing.Name} updated.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static void RestoreImageState(ProductFormModel model, Product? existing)
    {
        if (existing is not null && string.IsNullOrWhiteSpace(model.ExistingImageUrl))
            model.ExistingImageUrl = existing.ImageUrl;

        if (existing is not null) model.Id = existing.Id;
    }

    private async Task DeleteIfUnusedAsync(string? imageUrl)
    {
        if (!UploadStorage.IsUploadUrl(imageUrl)) return;

        var stillUsed = await _db.Products.AsNoTracking().AnyAsync(p => p.ImageUrl == imageUrl);
        if (!stillUsed) _storage.Delete(imageUrl);
    }

    private static bool IsAllowedImageUrl(string url)
    {
        if (url.Length is 0 or > 300 || url.Any(char.IsWhiteSpace)) return false;

        if (url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal))
            return true;

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }

    private static ProductFormModel ToForm(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Slug = p.Slug,
        Category = p.Category,
        ShortDescription = p.ShortDescription,
        Description = p.Description,
        Price = p.Price,
        CompareAtPrice = p.CompareAtPrice,
        ImageUrl = p.ImageUrl,
        ExistingImageUrl = p.ImageUrl,
        Rating = p.Rating,
        ReviewCount = p.ReviewCount,
        Badge = p.Badge,
        IsBestSeller = p.IsBestSeller,
        Stock = p.Stock
    };

    private void PrepareView(string title, string active)
    {
        ViewData["Title"] = title;
        ViewData["Active"] = active;
    }

    private async Task LoadCategoriesAsync()
    {
        ViewBag.Categories = await _db.Products.AsNoTracking()
            .Where(p => p.Category != "")
            .Select(p => p.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }
}

internal static class ModelStateExtensions
{
    public static bool HasError(this Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState, string key) =>
        modelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0;
}
