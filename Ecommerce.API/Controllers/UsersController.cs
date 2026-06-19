using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ecommerce.API.DTOs;
using Ecommerce.API.Repositories;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]  // all endpoints need a valid JWT
public class UsersController(IUserRepository repo) : ControllerBase
{
    private readonly IUserRepository _repo = repo;

    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ═══════════════════════════════════════════════════
    //  GET  /api/users  (Admin only)
    //  Returns all users — never expose to customers
    // ═══════════════════════════════════════════════════
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll()
    {
        var users = await _repo.GetAllAsync();
        return Ok(users.Select(ToResponse));
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/users/me
    //  Any logged-in user — returns their own profile
    // ═══════════════════════════════════════════════════
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await _repo.GetByIdAsync(CurrentUserId);
        return user is null ? NotFound() : Ok(ToResponse(user));
    }

    // ═══════════════════════════════════════════════════
    //  GET  /api/users/{id}  (Admin only)
    //  Fetch any user by ID
    // ═══════════════════════════════════════════════════
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _repo.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(ToResponse(user));
    }

    // ═══════════════════════════════════════════════════
    //  PUT  /api/users/me
    //  Any logged-in user — updates their own name
    // ═══════════════════════════════════════════════════
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateUserDto dto)
    {
        var user = await _repo.GetByIdAsync(CurrentUserId);
        if (user is null) return NotFound();

        user.Name = dto.Name;
        await _repo.UpdateAsync(user);
        await _repo.SaveChangesAsync();

        return Ok(ToResponse(user));
    }

    // ═══════════════════════════════════════════════════
    //  PUT  /api/users/me/password
    //  Change own password — must supply current password
    // ═══════════════════════════════════════════════════
    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        // GetByIdAsync uses AsNoTracking — need tracked entity for update
        var user = await _repo.GetByEmailAsync(
            User.FindFirstValue(ClaimTypes.Email)!);

        if (user is null) return NotFound();

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Current password is incorrect." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _repo.UpdateAsync(user);
        await _repo.SaveChangesAsync();

        return NoContent();
    }

    // ═══════════════════════════════════════════════════
    //  DELETE  /api/users/{id}  (Admin only)
    //  Hard delete a user account
    // ═══════════════════════════════════════════════════
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == CurrentUserId)
            return BadRequest(new { message = "Admins cannot delete their own account." });

        var user = await _repo.GetByIdAsync(id);
        if (user is null) return NotFound();

        await _repo.DeleteAsync(id);
        await _repo.SaveChangesAsync();
        return NoContent();
    }

    // ── Private mapper ────────────────────────────────
    private static UserResponseDto ToResponse(Ecommerce.API.Models.User u) => new()
    {
        Id = u.Id,
        Name = u.Name,
        Email = u.Email,
        Role = u.Role,
        CreatedAt = u.CreatedAt
    };
}