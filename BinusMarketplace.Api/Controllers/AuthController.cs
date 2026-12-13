using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Route("api/v1/auth")]
public class AuthController : ApiControllerBase
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);

    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwt;

    public AuthController(AppDbContext db, JwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var username = req.Username?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new ErrorResponse("Username dan kata sandi wajib diisi."));

        if (req.Password != req.ConfirmPassword)
            return BadRequest(new ErrorResponse("Kata sandi tidak cocok"));

        if (string.IsNullOrWhiteSpace(req.FirstName))
            return BadRequest(new ErrorResponse("Nama depan wajib diisi."));

        if (string.IsNullOrWhiteSpace(req.PhoneNumber) || !req.PhoneNumber.All(char.IsDigit))
            return BadRequest(new ErrorResponse("Nomor telepon harus berupa angka."));

        // Birth date validation: not in the future, and at least 13 years old.
        var today = DateTime.UtcNow.Date;
        if (req.BirthDate.Date > today)
            return BadRequest(new ErrorResponse("Tanggal lahir tidak boleh di masa depan."));

        var thirteenthBirthday = req.BirthDate.Date.AddYears(13);
        if (thirteenthBirthday > today)
            return BadRequest(new ErrorResponse("Usia minimal 13 tahun."));

        var exists = await _db.Users.AnyAsync(u => u.Username == username);
        if (exists)
            return Conflict(new ErrorResponse("Username telah digunakan, silakan pilih yang lain"));

        var user = new User
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName?.Trim(),
            BirthDate = req.BirthDate.Date,
            Gender = req.Gender?.Trim(),
            PhoneNumber = req.PhoneNumber.Trim(),
            Address = req.Address?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { message = "Registrasi berhasil!", user = user.ToDto(HttpContext) });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var username = req.Username?.Trim() ?? string.Empty;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

        // Keep timing/response uniform: unknown username behaves like bad password.
        if (user is null)
            return Unauthorized(new ErrorResponse("Username atau password salah"));

        // Brute-force lockout check.
        if (user.LockoutEndAt is { } lockUntil && lockUntil > DateTime.UtcNow)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new ErrorResponse("Terlalu banyak percobaan, coba lagi nanti"));
        }

        var ok = BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash);
        if (!ok)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedAttempts)
            {
                user.LockoutEndAt = DateTime.UtcNow.Add(LockoutWindow);
                user.FailedLoginCount = 0; // reset counter after locking
                await _db.SaveChangesAsync();
                return StatusCode(StatusCodes.Status429TooManyRequests,
                    new ErrorResponse("Terlalu banyak percobaan, coba lagi nanti"));
            }
            await _db.SaveChangesAsync();
            return Unauthorized(new ErrorResponse("Username atau password salah"));
        }

        // Success: reset lockout state, stamp last login.
        user.FailedLoginCount = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var (token, expires) = _jwt.CreateToken(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAt = expires,
            User = user.ToDto(HttpContext),
        });
    }
}
