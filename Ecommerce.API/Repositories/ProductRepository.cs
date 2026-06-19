using Microsoft.EntityFrameworkCore;
using Ecommerce.API.Data;
using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

public class ProductRepository(AppDbContext context)
    : IProductRepository
{
    private readonly AppDbContext _context = context;

    // ═══════════════════════════════════════════════════
    //  GENERIC CRUD  (IRepository<T> contract)
    // ═══════════════════════════════════════════════════

    public async Task<IEnumerable<Product>> GetAllAsync()
        => await _context.Products
                          .AsNoTracking()
                          .ToListAsync();

    public async Task<Product?> GetByIdAsync(int id)
        => await _context.Products
                          .AsNoTracking()
                          .FirstOrDefaultAsync(p => p.Id == id);

    public async Task AddAsync(Product product)
    {
        product.CreatedAt = DateTime.UtcNow;
        await _context.Products.AddAsync(product);
    }

    public Task UpdateAsync(Product product)
    {
        // Attach and mark every property as modified.
        // EF will generate UPDATE for all columns.
        _context.Products.Update(product);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is not null)
            _context.Products.Remove(product);
    }

    public async Task<bool> SaveChangesAsync()
        => await _context.SaveChangesAsync() > 0;

    // ═══════════════════════════════════════════════════
    //  PRODUCT-SPECIFIC  (IProductRepository contract)
    // ═══════════════════════════════════════════════════

    public async Task<IEnumerable<Product>> GetActiveProductsAsync()
        => await _context.Products
                          .Where(p => p.IsActive)
                          .AsNoTracking()
                          .ToListAsync();

    public async Task<IEnumerable<Product>> GetByCategoryAsync(string category)
        => await _context.Products
                          .Where(p => p.Category == category && p.IsActive)
                          .AsNoTracking()
                          .ToListAsync();

    public async Task<IEnumerable<Product>> SearchAsync(string keyword)
    {
        var lower = keyword.ToLower();
        return await _context.Products
            .Where(p => p.IsActive &&
                       (p.Name.ToLower().Contains(lower) ||
                        (p.Description != null &&
                         p.Description.ToLower().Contains(lower))))
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Product>> GetLowStockAsync(int threshold = 10)
        => await _context.Products
                          .Where(p => p.Stock < threshold && p.IsActive)
                          .AsNoTracking()
                          .OrderBy(p => p.Stock)
                          .ToListAsync();

    public async Task<bool> DecrementStockAsync(int productId, int quantity)
    {
        // FindAsync uses the primary key — no AsNoTracking here
        // because we NEED EF to track and update this entity.
        var product = await _context.Products.FindAsync(productId);

        if (product is null || product.Stock < quantity)
            return false;

        product.Stock -= quantity;
        return true;
        // Caller must call SaveChangesAsync() to persist.
    }

    public async Task<bool> ExistsAsync(string name)
        => await _context.Products
                          .AnyAsync(p => p.Name.ToLower() == name.ToLower());
}