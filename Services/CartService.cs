using System.Text.Json;
using AltheaStore.Data;
using AltheaStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Services;

public class CartService
{
    private const string SessionKey = "althea.cart";
    private readonly IHttpContextAccessor _http;

    public CartService(IHttpContextAccessor http) => _http = http;

    private ISession Session =>
        _http.HttpContext?.Session ?? throw new InvalidOperationException("Session is not available.");

    public Dictionary<int, int> GetItems()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<int, int>();
        return JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>();
    }

    private void Save(Dictionary<int, int> items)
    {
        if (items.Count == 0) Session.Remove(SessionKey);
        else Session.SetString(SessionKey, JsonSerializer.Serialize(items));
    }

    public void Add(int productId, int quantity)
    {
        var items = GetItems();
        items.TryGetValue(productId, out var current);
        items[productId] = Math.Clamp(current + quantity, 1, 20);
        Save(items);
    }

    public void SetQuantity(int productId, int quantity)
    {
        var items = GetItems();
        if (quantity <= 0) items.Remove(productId);
        else items[productId] = Math.Clamp(quantity, 1, 20);
        Save(items);
    }

    public void Remove(int productId)
    {
        var items = GetItems();
        items.Remove(productId);
        Save(items);
    }

    public void Clear() => Session.Remove(SessionKey);

    public int Count => GetItems().Values.Sum();

    public async Task<CartViewModel> GetCartAsync(AppDbContext db)
    {
        var items = GetItems();
        if (items.Count == 0) return new CartViewModel();

        var ids = items.Keys.ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();

        var lines = products
            .Where(p => items.ContainsKey(p.Id))
            .Select(p => new CartLine { Product = p, Quantity = items[p.Id] })
            .OrderByDescending(l => l.Product.IsBestSeller)
            .ThenBy(l => l.Product.Name)
            .ToList();

        return new CartViewModel { Lines = lines };
    }
}
