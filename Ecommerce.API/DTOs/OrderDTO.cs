using System.ComponentModel.DataAnnotations;
using Ecommerce.API.Models;

namespace Ecommerce.API.DTOs;

/// One line item inside a CreateOrderDto
public class OrderItemDto
{
    [Required, Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Required, Range(1, 100)]
    public int Quantity { get; set; }
}

/// What the client sends when placing an order (POST)
public class CreateOrderDto
{
    [Required, MinLength(1)]
    public List<OrderItemDto> Items { get; set; } = [];
}

/// What the client sends to update order status (PUT)
public class UpdateOrderStatusDto
{
    [Required]
    public OrderStatus Status { get; set; }
}

/// What the API sends back — a single order item
public class OrderItemResponseDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }  // UnitPrice * Quantity
}

/// What the API sends back — a full order
public class OrderResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTime PlacedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public List<OrderItemResponseDto> Items { get; set; } = [];
}