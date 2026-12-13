using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BinusMarketplace.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace BinusMarketplace.Api.Services;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "BinusMarketplace";
    public string Audience { get; set; } = "BinusMarketplace";
    public int ExpiryMinutes { get; set; } = 720;
}

public class JwtTokenService
{
    private readonly JwtOptions _opt;

    public JwtTokenService(JwtOptions opt) => _opt = opt;

    public (string token, DateTime expiresAt) CreateToken(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_opt.ExpiryMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}
