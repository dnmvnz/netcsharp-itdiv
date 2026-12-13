using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public NotificationsController(AppDbContext db) => _db = db;

    // GET /api/v1/notifications  (current user; raw timestamps, client formats relative time)
    [HttpGet]
    public async Task<ActionResult<List<NotificationDto>>> List()
    {
        var uid = CurrentUserId!.Value;
        var items = await _db.Notifications
            .Include(n => n.Sender)
            .Include(n => n.Product)
            .Where(n => n.RecipientUserId == uid)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return Ok(items.Select(n => n.ToDto()).ToList());
    }

    // POST /api/v1/notifications/{id}/read  (mark one as read; convenience for the client)
    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var uid = CurrentUserId!.Value;
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.RecipientUserId == uid);
        if (n is null)
            return NotFound(new ErrorResponse("Notifikasi tidak ditemukan."));

        n.IsRead = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
