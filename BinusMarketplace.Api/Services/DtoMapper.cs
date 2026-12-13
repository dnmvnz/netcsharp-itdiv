using BinusMarketplace.Api.Models;
using Microsoft.AspNetCore.Http;

namespace BinusMarketplace.Api.Services;

/// <summary>Turns entities into DTOs and builds absolute URLs for stored image paths.</summary>
public static class DtoMapper
{
    public static string? AbsoluteUrl(HttpContext ctx, string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var req = ctx.Request;
        var baseUrl = $"{req.Scheme}://{req.Host}{req.PathBase}";
        return $"{baseUrl}/{relativePath.TrimStart('/')}";
    }

    public static UserDto ToDto(this User u, HttpContext ctx) => new()
    {
        Id = u.Id,
        Username = u.Username,
        FirstName = u.FirstName,
        LastName = u.LastName,
        Gender = u.Gender,
        PhoneNumber = u.PhoneNumber,
        Address = u.Address,
        BirthDate = u.BirthDate,
        AvatarUrl = AbsoluteUrl(ctx, u.AvatarPath),
        LastLoginAt = u.LastLoginAt,
        CreatedAt = u.CreatedAt,
    };

    public static ProductDto ToDto(this Product p, HttpContext ctx) => new()
    {
        Id = p.Id,
        SellerId = p.SellerId,
        SellerName = p.Seller is null
            ? string.Empty
            : $"{p.Seller.FirstName} {p.Seller.LastName}".Trim(),
        SellerAvatarUrl = AbsoluteUrl(ctx, p.Seller?.AvatarPath),
        SellerLastLoginAt = p.Seller?.LastLoginAt,
        Name = p.Name,
        Price = p.Price,
        Description = p.Description,
        Status = p.Status,
        CreatedAt = p.CreatedAt,
        Images = p.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new ProductImageDto
            {
                Id = i.Id,
                Url = AbsoluteUrl(ctx, i.ImagePath) ?? string.Empty,
                SortOrder = i.SortOrder,
            })
            .ToList(),
    };

    public static CommentDto ToDto(this Comment c, HttpContext ctx) => new()
    {
        Id = c.Id,
        ProductId = c.ProductId,
        UserId = c.UserId,
        UserName = c.User is null
            ? string.Empty
            : $"{c.User.FirstName} {c.User.LastName}".Trim(),
        UserAvatarUrl = AbsoluteUrl(ctx, c.User?.AvatarPath),
        Body = c.Body,
        CreatedAt = c.CreatedAt,
    };

    public static NotificationDto ToDto(this Notification n) => new()
    {
        Id = n.Id,
        SenderUserId = n.SenderUserId,
        SenderName = n.Sender is null
            ? string.Empty
            : $"{n.Sender.FirstName} {n.Sender.LastName}".Trim(),
        ProductId = n.ProductId,
        ProductName = n.Product?.Name,
        MessagePreview = n.MessagePreview,
        CreatedAt = n.CreatedAt,
        IsRead = n.IsRead,
    };
}
