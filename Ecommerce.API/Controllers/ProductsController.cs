using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ecommerce.API.DTOs;
using Ecommerce.API.Models;
using Ecommerce.API.Repositories;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(IProductRepository repo) : ControllerBase
{
    private readonly IProductRepository _repo = repo;

    // ═══════════════════════════════════════════════════
    //  GET  /api/products
    //  Public — returns only active products
    // ═══════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? search)
    {
        IEnumerable<Product> products;

        if (!string.IsNullOrWhiteSpace(search))
            products = await _repo.SearchAsync(search);
        else if (!string.IsNullOrWhiteSpace(category))
            products = await _repo.GetByCategoryAsync(category);
        else
            products = await _repo.GetActiveProductsAsync();

        return Ok(products.Select(ToResponse));
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/products/{id}
    //  Public
    // ═══════════════════════════════════════════════════
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _repo.GetByIdAsync(id);

        return product is null
            ? NotFound(new { message = $"Product {id} not found." })
            : Ok(ToResponse(product));
    }

    // ═══════════════════════════════════════════════════
    //  POST  /api/products
    //  Admin only
    // ═══════════════════════════════════════════════════
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        if (await _repo.ExistsAsync(dto.Name))
            return Conflict(new { message = $"A product named '{dto.Name}' already exists." });

        var product = new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            Stock = dto.Stock,
            Category = dto.Category,
            IsActive = true
        };

        await _repo.AddAsync(product);
        await _repo.SaveChangesAsync();

        // 201 Created with Location header pointing to the new resource
        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            ToResponse(product));
    }

    // ═══════════════════════════════════════════════════
    //  PUT  /api/products/{id}
    //  Admin only
    // ═══════════════════════════════════════════════════
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var product = await _repo.GetByIdAsync(id);
        if (product is null)
            return NotFound(new { message = $"Product {id} not found." });

        // Map DTO fields onto the fetched entity
        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.Category = dto.Category;
        product.IsActive = dto.IsActive;

        await _repo.UpdateAsync(product);
        await _repo.SaveChangesAsync();

        return Ok(ToResponse(product));
    }

    // ═══════════════════════════════════════════════════
    //  DELETE  /api/products/{id}
    //  Admin only — soft delete (sets IsActive = false)
    // ═══════════════════════════════════════════════════
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _repo.GetByIdAsync(id);
        if (product is null)
            return NotFound(new { message = $"Product {id} not found." });

        // Soft delete — preserve order history that references this product
        product.IsActive = false;
        await _repo.UpdateAsync(product);
        await _repo.SaveChangesAsync();

        return NoContent();
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/products/low-stock
    //  Admin only
    // ═══════════════════════════════════════════════════
    [HttpGet("low-stock")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetLowStock([FromQuery] int threshold = 10)
    {
        var products = await _repo.GetLowStockAsync(threshold);
        return Ok(products.Select(ToResponse));
    }

    // ═══════════════════════════════════════════════════
    //  Private helper — maps Product entity → DTO
    //  Keeps mapping logic in one place
    // ═══════════════════════════════════════════════════
    private static ProductResponseDto ToResponse(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        Stock = p.Stock,
        Category = p.Category,
        IsActive = p.IsActive,
        CreatedAt = p.CreatedAt
    };
}