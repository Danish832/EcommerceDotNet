using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    // ── User-scoped queries ───────────────────────────

    /// All orders for a specific user, newest first
    Task<IEnumerable<Order>> GetByUserIdAsync(int userId);

    /// Single order with Items + Products eagerly loaded
    Task<Order?> GetWithItemsAsync(int orderId);

    // ── Status management ─────────────────────────────

    Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status);
    Task UpdateStatusAsync(int orderId, OrderStatus status);
}