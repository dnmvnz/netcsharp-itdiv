using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[ApiController]
[Route("api/v1/products/{productId:int}/comments")]
public class CommentsController : ApiControllerBase
{
    private const int MaxBodyLength = 500;

    private readonly AppDbContext _db;

    public CommentsController(AppDbContext db) => _db = db;

    // GET /api/v1/products/{productId}/comments
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<CommentDto>>> List(int productId)
    {
        var exists = await _db.Products.AnyAsync(p => p.Id == productId);
        if (!exists)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));

        var comments = await _db.Comments
            .Include(c => c.User)
            .Where(c => c.ProductId == productId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        return Ok(comments.Select(c => c.ToDto(HttpContext)).ToList());
    }

    // POST /api/v1/products/{productId}/comments  -> also notifies the seller
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<CommentDto>> Create(int productId, [FromBody] CreateCommentRequest req)
    {
        var uid = CurrentUserId!.Value;

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));

        var body = req.Body?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(body))
            return BadRequest(new ErrorResponse("Komentar tidak boleh kosong"));
        if (body.Length > MaxBodyLength)
            return BadRequest(new ErrorResponse($"Komentar maksimal {MaxBodyLength} karakter."));

        var comment = new Comment
        {
            ProductId = productId,
            UserId = uid,
            Body = body,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Comments.Add(comment);

        // Notify the seller (unless commenting on own product).
        if (product.SellerId != uid)
        {
            var preview = body.Length > 120 ? body[..120] : body;
            _db.Notifications.Add(new Notification
            {
                RecipientUserId = product.SellerId,
                SenderUserId = uid,
                ProductId = productId,
                MessagePreview = preview,
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
            });
        }

        await _db.SaveChangesAsync();
        await _db.Entry(comment).Reference(c => c.User).LoadAsync();

        return StatusCode(StatusCodes.Status201Created, comment.ToDto(HttpContext));
    }
}
