using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

public interface IUserRepository : IRepository<User>
{
    // ── Auth-specific lookups ─────────────────────────

    /// Used by AuthController to find user at login
    Task<User?> GetByEmailAsync(string email);

    /// Check before registration — no duplicate emails
    Task<bool> EmailExistsAsync(string email);
}