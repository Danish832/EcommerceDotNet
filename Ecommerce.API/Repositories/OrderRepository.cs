using Microsoft.EntityFrameworkCore;
using Ecommerce.API.Data;
using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

public class OrderRepository(AppDbContext context)
    : IOrderRepository
{
    private readonly AppDbContext _context = context;

    // ═══════════════════════════════════════════════════
    //  GENERIC CRUD  (IRepository<Order> contract)
    // ═══════════════════════════════════════════════════

    public async Task<IEnumerable<Order>> GetAllAsync()
        => await _context.Orders
                          .Include(o => o.User)
                          .AsNoTracking()
                          .ToListAsync();

    // Basic fetch by id — no items loaded (use GetWithItemsAsync for that)
    public async Task<Order?> GetByIdAsync(int id)
        => await _context.Orders
                          .AsNoTracking()
                          .FirstOrDefaultAsync(o => o.Id == id);

    public async Task AddAsync(Order order)
    {
        order.PlacedAt = DateTime.UtcNow;
        order.Status = OrderStatus.Pending;
        await _context.Orders.AddAsync(order);
    }

    public Task UpdateAsync(Order order)
    {
        _context.Orders.Update(order);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order is not null)
            _context.Orders.Remove(order);
    }

    public async Task<bool> SaveChangesAsync()
        => await _context.SaveChangesAsync() > 0;

    // ═══════════════════════════════════════════════════
    //  ORDER-SPECIFIC  (IOrderRepository contract)
    // ═══════════════════════════════════════════════════

    // All orders for one user, newest first
    public async Task<IEnumerable<Order>> GetByUserIdAsync(int userId)
        => await _context.Orders
                          .Where(o => o.UserId == userId)
                          .Include(o => o.Items)
                              .ThenInclude(i => i.Product)
                          .OrderByDescending(o => o.PlacedAt)
                          .AsNoTracking()
                          .ToListAsync();

    // Full order graph: Order + Items + each Item's Product
    public async Task<Order?> GetWithItemsAsync(int orderId)
        => await _context.Orders
                          .Include(o => o.User)
                          .Include(o => o.Items)
                              .ThenInclude(i => i.Product)
                          .AsNoTracking()
                          .FirstOrDefaultAsync(o => o.Id == orderId);

    public async Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status)
        => await _context.Orders
                          .Where(o => o.Status == status)
                          .Include(o => o.User)
                          .OrderByDescending(o => o.PlacedAt)
                          .AsNoTracking()
                          .ToListAsync();

    // Targeted status update — no need to load the full entity
    public async Task UpdateStatusAsync(int orderId, OrderStatus status)
    {
        var order = await _context.Orders.FindAsync(orderId);
        if (order is null) return;

        order.Status = status;

        if (status == OrderStatus.Shipped)
            order.ShippedAt = DateTime.UtcNow;

        // No SaveChangesAsync here — caller controls the transaction
    }
}