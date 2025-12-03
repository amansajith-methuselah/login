using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Duende.Bff;

namespace BffServer.Controllers;

/// <summary>
/// API endpoints protected by BFF pattern
/// BFF automatically handles anti-forgery and token management
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ApiController : ControllerBase
{
    private readonly ILogger<ApiController> _logger;

    public ApiController(ILogger<ApiController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Simple test endpoint to verify BFF API is working
    /// </summary>
    [HttpGet("test")]
    public IActionResult Test()
    {
        _logger.LogInformation("API test endpoint called by user: {Username}", User.Identity?.Name);

        return Ok(new
        {
            message = "BFF API is working!",
            user = User.Identity?.Name,
            timestamp = DateTime.UtcNow,
            authenticated = User.Identity?.IsAuthenticated ?? false
        });
    }

    /// <summary>
    /// Example endpoint that would call backend API
    /// In real implementation, use YARP reverse proxy configuration
    /// </summary>
    [HttpGet("data")]
    public IActionResult GetData()
    {
        _logger.LogInformation("GetData called by user: {Username}", User.Identity?.Name);

        // This is a placeholder - in real implementation you would:
        // 1. Configure YARP routes in appsettings.json to proxy to backend
        // 2. Or use HttpClient with token management (Duende.AccessTokenManagement)

        return Ok(new
        {
            message = "Sample data from BFF",
            user = User.Identity?.Name,
            data = new[] { "item1", "item2", "item3" }
        });
    }
}