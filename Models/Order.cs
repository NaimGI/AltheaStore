using System.ComponentModel.DataAnnotations;

namespace AltheaStore.Models;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Rejected
}

public class Order
{
    public int Id { get; set; }

    [MaxLength(30)]
    public string OrderNumber { get; set; } = "";

    [Required, MaxLength(120)]
    public string CustomerName { get; set; } = "";

    [Required, MaxLength(160)]
    public string Email { get; set; } = "";

    [MaxLength(40)]
    public string Phone { get; set; } = "";

    [Required, MaxLength(300)]
    public string Address { get; set; } = "";

    [Required, MaxLength(100)]
    public string City { get; set; } = "";

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    [MaxLength(80)]
    public string Country { get; set; } = "";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Shipping { get; set; }

    public decimal Total { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [MaxLength(400)]
    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
