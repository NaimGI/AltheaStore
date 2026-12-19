using System.ComponentModel.DataAnnotations;

namespace AltheaStore.Models;

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(120)]
    public string Slug { get; set; } = "";

    [MaxLength(60)]
    public string Category { get; set; } = "";

    [MaxLength(400)]
    public string ShortDescription { get; set; } = "";

    public string Description { get; set; } = "";

    public decimal Price { get; set; }

    public decimal? CompareAtPrice { get; set; }

    [MaxLength(300)]
    public string ImageUrl { get; set; } = "";

    public double Rating { get; set; }

    public int ReviewCount { get; set; }

    [MaxLength(30)]
    public string? Badge { get; set; }

    public bool IsBestSeller { get; set; } = true;

    public int Stock { get; set; } = 50;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
