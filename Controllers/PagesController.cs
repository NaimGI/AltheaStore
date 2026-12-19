using AltheaStore.Data;
using AltheaStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Controllers;

public class PagesController : Controller
{
    private readonly AppDbContext _db;

    public PagesController(AppDbContext db) => _db = db;

    [HttpGet("/contact")]
    public IActionResult Contact()
    {
        ViewData["Title"] = "Contact Us";
        return View();
    }

    [HttpGet("/faq")]
    public IActionResult Faq()
    {
        ViewData["Title"] = "Frequently Asked Questions";
        return View();
    }

    [HttpGet("/shipping")]
    public IActionResult Shipping()
    {
        ViewData["Title"] = "Shipping Info";
        return View();
    }

    [HttpGet("/returns")]
    public IActionResult Returns()
    {
        ViewData["Title"] = "Returns";
        return View();
    }

    [HttpGet("/privacy")]
    public IActionResult Privacy()
    {
        ViewData["Title"] = "Privacy Policy";
        return View();
    }

    [HttpGet("/terms")]
    public IActionResult Terms()
    {
        ViewData["Title"] = "Terms & Conditions";
        return View();
    }

    [HttpGet("/track-order")]
    public async Task<IActionResult> TrackOrder(string? order)
    {
        ViewData["Title"] = "Track Order";

        var query = (order ?? "").Trim();
        if (query.Length > 40) query = query[..40];

        var model = new TrackOrderViewModel { Query = query };
        if (query.Length > 0)
        {
            model.Searched = true;
            var normalized = query.ToUpperInvariant();
            model.Order = await _db.Orders.AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == normalized);
        }

        return View(model);
    }
}
