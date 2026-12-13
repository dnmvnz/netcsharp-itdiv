using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Route("api/v1/profile")]
[Authorize]
public class ProfileController : ApiControllerBase
{
    private const long MaxAvatarBytes = 2 * 1024 * 1024; // 2MB

    private readonly AppDbContext _db;
    private readonly ImageStorageService _images;

    public ProfileController(AppDbContext db, ImageStorageService images)
    {
        _db = db;
        _images = images;
    }

    // GET /api/v1/profile
    [HttpGet]
    public async Task<ActionResult<UserDto>> Get()
    {
        var uid = CurrentUserId!.Value;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == uid);
        if (user is null) return NotFound(new ErrorResponse("Pengguna tidak ditemukan."));
        return Ok(user.ToDto(HttpContext));
    }

    // PUT /api/v1/profile  (multipart: First/Last/Phone/Address/Gender + optional avatar file)
    [HttpPut]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<ActionResult<UserDto>> Update([FromForm] UpdateProfileRequest req, IFormFile? avatar)
    {
        var uid = CurrentUserId!.Value;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == uid);
        if (user is null) return NotFound(new ErrorResponse("Pengguna tidak ditemukan."));

        if (string.IsNullOrWhiteSpace(req.FirstName))
            return BadRequest(new ErrorResponse("Nama depan wajib diisi."));
        if (string.IsNullOrWhiteSpace(req.PhoneNumber) || !req.PhoneNumber.All(char.IsDigit))
            return BadRequest(new ErrorResponse("Nomor telepon harus berupa angka."));
        if (string.IsNullOrWhiteSpace(req.Address))
            return BadRequest(new ErrorResponse("Alamat wajib diisi."));

        if (avatar is not null)
        {
            if (!_images.IsAllowed(avatar, out var err))
                return BadRequest(new ErrorResponse(err));
            if (!_images.IsWithinSize(avatar, MaxAvatarBytes, out var sizeErr))
                return BadRequest(new ErrorResponse(sizeErr));
            user.AvatarPath = await _images.SaveAsync(avatar);
        }

        user.FirstName = req.FirstName.Trim();
        user.LastName = req.LastName?.Trim();
        user.PhoneNumber = req.PhoneNumber.Trim();
        user.Address = req.Address.Trim();
        user.Gender = req.Gender?.Trim();

        await _db.SaveChangesAsync();
        return Ok(user.ToDto(HttpContext));
    }

    // PUT /api/v1/profile/password  (isolated from profile form)
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var uid = CurrentUserId!.Value;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == uid);
        if (user is null) return NotFound(new ErrorResponse("Pengguna tidak ditemukan."));

        if (string.IsNullOrWhiteSpace(req.CurrentPassword) ||
            string.IsNullOrWhiteSpace(req.NewPassword) ||
            string.IsNullOrWhiteSpace(req.ConfirmPassword))
            return BadRequest(new ErrorResponse("Semua kolom kata sandi wajib diisi."));

        if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
            return BadRequest(new ErrorResponse("Kata sandi saat ini salah."));

        if (req.NewPassword != req.ConfirmPassword)
            return BadRequest(new ErrorResponse("Sandi baru tidak cocok"));

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
