using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

/// <summary>
/// Extends IRepository<Product> with product-specific queries
/// that don't make sense on a generic interface.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    // ── Filtered queries ──────────────────────────────

    /// Returns only products where IsActive == true
    Task<IEnumerable<Product>> GetActiveProductsAsync();

    /// Filter by category (e.g. "Electronics", "Clothing")
    Task<IEnumerable<Product>> GetByCategoryAsync(string category);

    /// Full-text search on Name and Description
    Task<IEnumerable<Product>> SearchAsync(string keyword);

    // ── Stock management ──────────────────────────────

    /// Returns products where Stock < threshold
    Task<IEnumerable<Product>> GetLowStockAsync(int threshold = 10);

    /// Reduces Stock by quantity. Returns false if insufficient.
    Task<bool> DecrementStockAsync(int productId, int quantity);

    // ── Existence check ───────────────────────────────

    /// True if a product with this name already exists
    Task<bool> ExistsAsync(string name);
}