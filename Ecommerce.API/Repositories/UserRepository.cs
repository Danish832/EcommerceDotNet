using Microsoft.EntityFrameworkCore;
using Ecommerce.API.Data;
using Ecommerce.API.Models;

namespace Ecommerce.API.Repositories;

public class UserRepository(AppDbContext context)
    : IUserRepository
{
    private readonly AppDbContext _context = context;

    // ═══════════════════════════════════════════════════
    //  GENERIC CRUD  (IRepository<User> contract)
    // ═══════════════════════════════════════════════════

    // Admin only — never expose raw user list to customers
    public async Task<IEnumerable<User>> GetAllAsync()
        => await _context.Users
                          .AsNoTracking()
                          .ToListAsync();

    public async Task<User?> GetByIdAsync(int id)
        => await _context.Users
                          .AsNoTracking()
                          .FirstOrDefaultAsync(u => u.Id == id);

    public async Task AddAsync(User user)
    {
        // PasswordHash must already be set by the caller (AuthController)
        // before calling AddAsync. Never hash inside the repository.
        user.CreatedAt = DateTime.UtcNow;
        await _context.Users.AddAsync(user);
    }

    public Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user is not null)
            _context.Users.Remove(user);
    }

    public async Task<bool> SaveChangesAsync()
        => await _context.SaveChangesAsync() > 0;

    // ═══════════════════════════════════════════════════
    //  USER-SPECIFIC  (IUserRepository contract)
    // ═══════════════════════════════════════════════════

    // Used by AuthController at login — must track entity
    // so BCrypt can verify PasswordHash
    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users
                          .FirstOrDefaultAsync(u =>
                              u.Email.ToLower() == email.ToLower());

    // Registration guard — call before AddAsync
    public async Task<bool> EmailExistsAsync(string email)
        => await _context.Users
                          .AnyAsync(u =>
                              u.Email.ToLower() == email.ToLower());
}