using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace BinusMarketplace.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Current authenticated user id, or null when not authenticated.</summary>
    protected int? CurrentUserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub");
            return int.TryParse(raw, out var id) ? id : null;
        }
    }
}
