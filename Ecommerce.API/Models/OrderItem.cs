using System.ComponentModel.DataAnnotations.Schema;

namespace Ecommerce.API.Models;

public class OrderItem
{
    public int Id { get; set; }

    // Foreign key → Order
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // Foreign key → Product
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }

    // Snapshot of price at time of purchase
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
}