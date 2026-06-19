using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.DTOs;

/// What the client sends to update their profile (PUT)
public class UpdateUserDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

/// What the client sends to change password
public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

/// What the API sends back — safe user profile (no password hash!)
public class UserResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// Register and Login DTOs live in AuthDto.cs (see AuthController)..