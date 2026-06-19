using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ecommerce.API.DTOs;
using Ecommerce.API.Models;
using Ecommerce.API.Repositories;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]  // entire controller requires a valid JWT
public class OrdersController(
    IOrderRepository orderRepo,
    IProductRepository productRepo) : ControllerBase
{
    private readonly IOrderRepository _orderRepo = orderRepo;
    private readonly IProductRepository _productRepo = productRepo;

    // Helper — reads the user's Id from their JWT claims
    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ═══════════════════════════════════════════════════
    //  GET  /api/orders/my
    //  Customer sees their own orders only
    // ═══════════════════════════════════════════════════
    [HttpGet("my")]
    public async Task<IActionResult> GetMyOrders()
    {
        var orders = await _orderRepo.GetByUserIdAsync(CurrentUserId);
        return Ok(orders.Select(ToResponse));
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/orders/{id}
    //  Customer can only fetch their own order
    //  Admin can fetch any order
    // ═══════════════════════════════════════════════════
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await _orderRepo.GetWithItemsAsync(id);
        if (order is null) return NotFound();

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && order.UserId != CurrentUserId)
            return Forbid(); // 403 — authenticated but not allowed

        return Ok(ToResponse(order));
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/orders  (Admin only)
    //  All orders, optionally filtered by status
    // ═══════════════════════════════════════════════════
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll([FromQuery] OrderStatus? status)
    {
        var orders = status.HasValue
            ? await _orderRepo.GetByStatusAsync(status.Value)
            : await _orderRepo.GetAllAsync();

        return Ok(orders.Select(ToResponse));
    }

    // ═══════════════════════════════════════════════════
    //  POST  /api/orders
    //  Any logged-in customer can place an order
    // ═══════════════════════════════════════════════════
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto)
    {
        var orderItems = new List<OrderItem>();
        decimal total = 0;

        // Validate each item and build OrderItems list
        foreach (var itemDto in dto.Items)
        {
            var product = await _productRepo.GetByIdAsync(itemDto.ProductId);

            if (product is null || !product.IsActive)
                return BadRequest(new
                {
                    message = $"Product {itemDto.ProductId} is unavailable."
                });

            if (product.Stock < itemDto.Quantity)
                return BadRequest(new
                {
                    message = $"Insufficient stock for '{product.Name}'. Available: {product.Stock}."
                });

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = itemDto.Quantity,
                UnitPrice = product.Price   // snapshot price at purchase time
            });

            total += product.Price * itemDto.Quantity;
        }

        // Build the Order entity
        var order = new Order
        {
            UserId = CurrentUserId,
            Items = orderItems,
            TotalAmount = total
        };

        await _orderRepo.AddAsync(order);

        // Decrement stock for every item — batched before SaveChanges
        foreach (var itemDto in dto.Items)
            await _productRepo.DecrementStockAsync(itemDto.ProductId, itemDto.Quantity);

        // Single SaveChanges = one transaction for order + all stock updates
        await _orderRepo.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(order));
    }

    // ═══════════════════════════════════════════════════
    //  PUT  /api/orders/{id}/status  (Admin only)
    //  Update order status (Pending → Shipped etc.)
    // ═══════════════════════════════════════════════════
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(
        int id, [FromBody] UpdateOrderStatusDto dto)
    {
        var order = await _orderRepo.GetByIdAsync(id);
        if (order is null) return NotFound();

        await _orderRepo.UpdateStatusAsync(id, dto.Status);
        await _orderRepo.SaveChangesAsync();

        return NoContent();
    }

    // ═══════════════════════════════════════════════════
    //  DELETE  /api/orders/{id}  (Admin only)
    //  Hard cancel — only allowed on Pending orders
    // ═══════════════════════════════════════════════════
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _orderRepo.GetByIdAsync(id);
        if (order is null) return NotFound();

        if (order.Status != OrderStatus.Pending)
            return BadRequest(new { message = "Only Pending orders can be deleted." });

        await _orderRepo.DeleteAsync(id);
        await _orderRepo.SaveChangesAsync();
        return NoContent();
    }

    // ── Private mapper ────────────────────────────────
    private static OrderResponseDto ToResponse(Order o) => new()
    {
        Id = o.Id,
        UserId = o.UserId,
        UserName = o.User?.Name ?? string.Empty,
        Status = o.Status.ToString(),
        TotalAmount = o.TotalAmount,
        PlacedAt = o.PlacedAt,
        ShippedAt = o.ShippedAt,
        Items = o.Items?.Select(i => new OrderItemResponseDto
        {
            ProductId = i.ProductId,
            ProductName = i.Product?.Name ?? string.Empty,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.UnitPrice * i.Quantity
        }).ToList() ?? []
    };
}