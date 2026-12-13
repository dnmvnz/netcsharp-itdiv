using System.ComponentModel.DataAnnotations;

namespace BinusMarketplace.Api.Models;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? LastName { get; set; }

    public DateTime BirthDate { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? AvatarPath { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Brute-force lockout tracking.
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndAt { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}

public static class ProductStatus
{
    public const string Active = "active";
    public const string Sold = "sold";
}

public class Product
{
    public int Id { get; set; }

    public int SellerId { get; set; }
    public User? Seller { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = ProductStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}

public class ProductImage
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, MaxLength(500)]
    public string ImagePath { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public class Comment
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    [Required, MaxLength(500)]
    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public int Id { get; set; }

    public int RecipientUserId { get; set; }
    public User? Recipient { get; set; }

    public int SenderUserId { get; set; }
    public User? Sender { get; set; }

    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    [MaxLength(600)]
    public string? MessagePreview { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; }
}
