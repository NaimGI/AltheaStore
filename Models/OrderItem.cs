using System.ComponentModel.DataAnnotations;

namespace AltheaStore.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int ProductId { get; set; }

    [MaxLength(120)]
    public string ProductName { get; set; } = "";

    [MaxLength(300)]
    public string ImageUrl { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
