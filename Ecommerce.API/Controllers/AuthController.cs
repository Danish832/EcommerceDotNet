using Microsoft.AspNetCore.Mvc;
using Ecommerce.API.DTOs;
using Ecommerce.API.Models;
using Ecommerce.API.Repositories;
using Ecommerce.API.Services;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IUserRepository userRepo,
    IJwtService jwtService) : ControllerBase
{
    private readonly IUserRepository _userRepo = userRepo;
    private readonly IJwtService _jwtService = jwtService;

    // ═══════════════════════════════════════════════════
    //  POST  /api/auth/register
    //  Public — creates a new Customer account
    // ═══════════════════════════════════════════════════
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (await _userRepo.EmailExistsAsync(dto.Email))
            return Conflict(new { message = "An account with this email already exists." });

        var user = new User
        {
            Name = dto.Name,
            Email = dto.Email,
            // Hash happens here — repository never sees the raw password
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = "Customer" // only seeded admins get "Admin"
        };

        await _userRepo.AddAsync(user);
        await _userRepo.SaveChangesAsync();

        var token = _jwtService.GenerateToken(user);

        return CreatedAtAction(nameof(Register), new AuthResponseDto
        {
            Token = token,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60)
        });
    }

    // ═══════════════════════════════════════════════════
    //  POST  /api/auth/login
    //  Public — verifies credentials, returns JWT
    // ═══════════════════════════════════════════════════
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        // Repository pattern in action — controller has no idea
        // this is EF Core + SQL underneath. Could be Mongo,
        // a fake in-memory store, anything implementing IUserRepository.
        var user = await _userRepo.GetByEmailAsync(dto.Email);

        // Deliberately vague error — don't reveal whether the
        // email exists or the password was wrong. Prevents
        // attackers from enumerating valid accounts.
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var token = _jwtService.GenerateToken(user);

        return Ok(new AuthResponseDto
        {
            Token = token,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60)
        });
    }
}