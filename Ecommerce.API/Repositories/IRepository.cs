using Ecommerce.API.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Reflection.Metadata;
using System.Security.AccessControl;
using Azure;

namespace Ecommerce.API.Repositories;

/// <summary>
/// Generic repository contract. Every entity-specific
/// repository interface extends this one.
/// Controllers depend on these interfaces — never on
/// AppDbContext or EF Core directly.
/// </summary>
public interface IRepository<T> where T : class
{
    // ── Read ──────────────────────────────────────────
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);

    // ── Write ─────────────────────────────────────────
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);

    // ── Persist ───────────────────────────────────────
    // Call after Add/Update/Delete to commit to the DB.
    // Keeping it on the interface lets you control
    // transactions — batch multiple changes, then save once.
    Task<bool> SaveChangesAsync();
}

//public interface IRepository<T> where T : class
//public → Accessible from anywhere.
//interface → Defines a contract(what methods must exist, not how they work).
//IRepository → Interface name(I prefix is C# convention for interfaces).
//<T> → Generic type parameter; allows reuse for any entity(User, Product, etc.).
//where T : class → Constraint; T must be a reference type(class).


//Task<IEnumerable<T>> GetAllAsync();
//Task → Represents an asynchronous operation.
//IEnumerable<T> → Collection of T objects.
//GetAllAsync() → Returns all records asynchronously.