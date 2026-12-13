using System.ComponentModel.DataAnnotations;

namespace BinusMarketplace.Api.Models;

// ---- Auth ----
public class RegisterRequest
{
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
    [Required] public string ConfirmPassword { get; set; } = string.Empty;
    [Required] public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    [Required] public DateTime BirthDate { get; set; }
    public string? Gender { get; set; }
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
}

public class LoginRequest
{
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
}

// ---- User / Profile ----
public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public DateTime BirthDate { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpdateProfileRequest
{
    [Required] public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    [Required] public string Address { get; set; } = string.Empty;
    public string? Gender { get; set; }
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = string.Empty;
    [Required] public string NewPassword { get; set; } = string.Empty;
    [Required] public string ConfirmPassword { get; set; } = string.Empty;
}

// ---- Product ----
public class ProductDto
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public string? SellerAvatarUrl { get; set; }
    public DateTime? SellerLastLoginAt { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = ProductStatus.Active;
    public DateTime CreatedAt { get; set; }
    public List<ProductImageDto> Images { get; set; } = new();
}

public class ProductImageDto
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class ProductListResponse
{
    public List<ProductDto> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

public class UpdateProductRequest
{
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [Range(0.01, double.MaxValue)] public decimal Price { get; set; }
    [MaxLength(2000)] public string? Description { get; set; }
}

// ---- Comment ----
public class CommentDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UserAvatarUrl { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateCommentRequest
{
    [Required] public string Body { get; set; } = string.Empty;
}

// ---- Notification ----
public class NotificationDto
{
    public int Id { get; set; }
    public int SenderUserId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public int? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? MessagePreview { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

// ---- Generic error ----
public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public ErrorResponse() { }
    public ErrorResponse(string message) { Message = message; }
}
