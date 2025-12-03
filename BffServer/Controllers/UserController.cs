using BffServer.Services;
using Microsoft.AspNetCore.Mvc;

namespace BffServer.Controllers;

[ApiController]
[Route("api")] // ✅ Changed from "bff" to "api"
public class UserController : ControllerBase
{
    private readonly ILogger<UserController> _logger;
    private readonly ITenantService _tenantService;

    public UserController(ILogger<UserController> logger, ITenantService tenantService)
    {
        _logger = logger;
        _tenantService = tenantService;
    }

    [HttpGet("user")]
    public IActionResult GetUser()
    {
        // ✅ Check if tenant context exists (not null and not empty)
        var currentTenantId = _tenantService.GetCurrentTenantId();

        if (string.IsNullOrEmpty(currentTenantId))
        {
            _logger.LogWarning("No tenant context available for user check");
            return Ok(new { isAuthenticated = false, error = "No tenant context" });
        }

        if (User?.Identity?.IsAuthenticated != true)
        {
            _logger.LogInformation("User not authenticated");
            return Ok(new { isAuthenticated = false });
        }

        var claims = User.Claims.Select(c => new
        {
            type = c.Type,
            value = c.Value
        }).ToDictionary(c => c.type, c => c.value);

        var userInfo = new
        {
            isAuthenticated = true,
            username = User.Identity.Name, // ✅ Added username field
            name = User.FindFirst("name")?.Value ?? User.Identity.Name,
            email = User.FindFirst("email")?.Value,
            sub = User.FindFirst("sub")?.Value,
            claims = claims
        };

        _logger.LogInformation("User info retrieved for: {Name}", userInfo.name);

        return Ok(userInfo);
    }
}