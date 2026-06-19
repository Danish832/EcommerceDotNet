using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Models;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = "Customer"; // "Customer" | "Admin"

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property — one User has many Orders
    public ICollection<Order> Orders { get; set; } = [];
}