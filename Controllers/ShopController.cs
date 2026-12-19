using System.Globalization;
using AltheaStore.Data;
using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

public class ShopController : Controller
{
    private readonly AppDbContext _db;
    private readonly SiteSettingsService _settings;

    public ShopController(AppDbContext db, SiteSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    [HttpGet("collections/{slug}")]
    public async Task<IActionResult> Index(string slug, string? sort, string? q)
    {
        slug = slug.Trim().ToLowerInvariant();
        var query = _db.Products.AsNoTracking().AsQueryable();
        var search = (q ?? "").Trim();
        if (search.Length > 80) search = search[..80];

        string title;

        if (search.Length > 0)
        {
            title = "Search";
            var term = search.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Category.ToLower().Contains(term) ||
                p.ShortDescription.ToLower().Contains(term));
        }
        else if (slug is "all" or "all-products" or "shop-all")
        {
            title = "Shop All";
        }
        else if (slug == "best-sellers")
        {
            title = "Best Sellers";
            query = query.Where(p => p.IsBestSeller);
        }
        else
        {
            title = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(slug.Replace('-', ' '));
            query = query.Where(p => p.Category.ToLower() == slug);
        }

        var products = await query.ToListAsync();

        products = (sort ?? "featured") switch
        {
            "price-asc" => products.OrderBy(p => p.Price).ToList(),
            "price-desc" => products.OrderByDescending(p => p.Price).ToList(),
            "newest" => products.OrderByDescending(p => p.CreatedAt).ToList(),
            "name" => products.OrderBy(p => p.Name).ToList(),
            _ => products.OrderByDescending(p => p.Rating).ThenByDescending(p => p.ReviewCount).ToList()
        };

        var categories = await _db.Products.AsNoTracking()
            .Where(p => p.Category != "")
            .Select(p => p.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        return View(new CollectionViewModel
        {
            Title = title,
            Slug = slug,
            Sort = sort ?? "featured",
            Query = search,
            Products = products,
            Categories = categories
        });
    }

    [HttpGet("products/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var product = await _db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Slug == slug);

        if (product is null) return NotFound();

        var related = await _db.Products.AsNoTracking()
            .Where(p => p.Id != product.Id && p.Category == product.Category)
            .OrderByDescending(p => p.Rating)
            .Take(4)
            .ToListAsync();

        if (related.Count < 4)
        {
            var fill = await _db.Products.AsNoTracking()
                .Where(p => p.Id != product.Id && p.Category != product.Category)
                .OrderByDescending(p => p.Rating)
                .Take(4 - related.Count)
                .ToListAsync();
            related.AddRange(fill);
        }

        return View(new ProductDetailViewModel
        {
            Product = product,
            Related = related,
            Settings = _settings.Get()
        });
    }
}
