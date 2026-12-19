using AltheaStore.Data;
using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly SiteSettingsService _settings;

    public HomeController(AppDbContext db, SiteSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<IActionResult> Index()
    {
        var bestSellers = await _db.Products.AsNoTracking()
            .Where(p => p.IsBestSeller)
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.ReviewCount)
            .Take(8)
            .ToListAsync();

        if (bestSellers.Count < 8)
        {
            var fill = await _db.Products.AsNoTracking()
                .Where(p => !p.IsBestSeller)
                .OrderByDescending(p => p.Rating)
                .ThenByDescending(p => p.ReviewCount)
                .Take(8 - bestSellers.Count)
                .ToListAsync();
            bestSellers.AddRange(fill);
        }

        var newArrivals = await _db.Products.AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        return View(new HomeViewModel
        {
            BestSellers = bestSellers,
            NewArrivals = newArrivals,
            Settings = _settings.Get()
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
