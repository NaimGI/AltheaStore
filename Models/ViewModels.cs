using System.ComponentModel.DataAnnotations;
using AltheaStore.Services;
using Microsoft.AspNetCore.Http;

namespace AltheaStore.Models;

public class HomeViewModel
{
    public List<Product> BestSellers { get; set; } = new();
    public List<Product> NewArrivals { get; set; } = new();
    public SiteSettings Settings { get; set; } = new();
}

public class CollectionViewModel
{
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Sort { get; set; } = "featured";
    public string Query { get; set; } = "";
    public List<Product> Products { get; set; } = new();
    public List<string> Categories { get; set; } = new();
}

public class ProductDetailViewModel
{
    public Product Product { get; set; } = new();
    public List<Product> Related { get; set; } = new();
    public SiteSettings Settings { get; set; } = new();
}

public class CartLine
{
    public Product Product { get; set; } = new();
    public int Quantity { get; set; }
    public decimal LineTotal => Product.Price * Quantity;
}

public class CartViewModel
{
    public List<CartLine> Lines { get; set; } = new();
    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Shipping => StoreSettings.ShippingFor(Subtotal);
    public decimal Total => Subtotal + Shipping;
    public int Count => Lines.Sum(l => l.Quantity);
    public decimal FreeShippingRemaining => Math.Max(0, StoreSettings.FreeShippingThreshold - Subtotal);
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Please enter your full name."), StringLength(120)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(160)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter a phone number.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(40)]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Please enter your address."), StringLength(300)]
    public string Address { get; set; } = "";

    [Required(ErrorMessage = "Please enter your city."), StringLength(100)]
    public string City { get; set; } = "";

    [StringLength(20)]
    public string? PostalCode { get; set; }

    [Required(ErrorMessage = "Please enter your country."), StringLength(80)]
    public string Country { get; set; } = "Tunisia";

    [StringLength(500)]
    public string? Notes { get; set; }

    public CartViewModel Cart { get; set; } = new();
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your username.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; }
}

public class AdminOrdersViewModel
{
    public List<Order> Orders { get; set; } = new();
    public OrderStatus? Filter { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
    public int FilteredCount { get; set; }
    public int TotalPages { get; set; } = 1;
    public int PendingCount { get; set; }
    public int ConfirmedCount { get; set; }
    public int RejectedCount { get; set; }
    public int OrdersToday { get; set; }
    public decimal Revenue { get; set; }
}

public class AdminProductsViewModel
{
    public List<Product> Products { get; set; } = new();
    public string Query { get; set; } = "";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;
    public int FilteredCount { get; set; }
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }
    public decimal InventoryValue { get; set; }
}

public class AdminPagerViewModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
    public string Action { get; set; } = "Index";
    public string Controller { get; set; } = "";
    public string? Query { get; set; }
    public OrderStatus? Status { get; set; }
    public string ItemLabel { get; set; } = "items";

    public int FirstItem => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
    public int LastItem => Math.Min(Page * PageSize, TotalCount);

    /// <summary>Page numbers to render, with null marking an ellipsis gap.</summary>
    public IReadOnlyList<int?> PageLinks
    {
        get
        {
            var links = new List<int?>();
            if (TotalPages <= 7)
            {
                for (var i = 1; i <= TotalPages; i++) links.Add(i);
                return links;
            }

            links.Add(1);
            var start = Math.Max(2, Page - 1);
            var end = Math.Min(TotalPages - 1, Page + 1);
            if (start > 2) links.Add(null);
            for (var i = start; i <= end; i++) links.Add(i);
            if (end < TotalPages - 1) links.Add(null);
            links.Add(TotalPages);
            return links;
        }
    }
}

public class ProductFormModel
{
    public int Id { get; set; }
    public bool IsNew => Id == 0;

    [Required(ErrorMessage = "Enter a product name.")]
    [StringLength(120, ErrorMessage = "Name must be 120 characters or fewer.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Enter a URL slug.")]
    [StringLength(120, ErrorMessage = "Slug must be 120 characters or fewer.")]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Use lowercase letters, numbers and single hyphens only (e.g. relief-cream-345).")]
    public string Slug { get; set; } = "";

    [Required(ErrorMessage = "Enter a category.")]
    [StringLength(60, ErrorMessage = "Category must be 60 characters or fewer.")]
    public string Category { get; set; } = "";

    [StringLength(400, ErrorMessage = "Short description must be 400 characters or fewer.")]
    public string? ShortDescription { get; set; } = "";

    [StringLength(20000, ErrorMessage = "Description must be 20000 characters or fewer.")]
    public string? Description { get; set; } = "";

    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0.")]
    public decimal? Price { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Compare-at price must be greater than 0.")]
    public decimal? CompareAtPrice { get; set; }

    [StringLength(300, ErrorMessage = "Image URL must be 300 characters or fewer.")]
    public string? ImageUrl { get; set; } = "";

    public IFormFile? ImageFile { get; set; }

    public bool RemoveImage { get; set; }

    public string? ExistingImageUrl { get; set; } = "";

    [Range(0, 5, ErrorMessage = "Rating must be between 0 and 5.")]
    public double Rating { get; set; } = 4.8;

    [Range(0, 1000000, ErrorMessage = "Review count must be 0 or more.")]
    public int ReviewCount { get; set; }

    [StringLength(30, ErrorMessage = "Badge must be 30 characters or fewer.")]
    public string? Badge { get; set; }

    public bool IsBestSeller { get; set; } = true;

    [Range(0, 1000000, ErrorMessage = "Stock must be 0 or more.")]
    public int Stock { get; set; } = 50;
}

public class AdminSettingsViewModel
{
    public SiteSettings Settings { get; set; } = new();
    public string? VideoFileName { get; set; }
}

public class TrackOrderViewModel
{
    public string Query { get; set; } = "";
    public Order? Order { get; set; }
    public bool Searched { get; set; }
}
