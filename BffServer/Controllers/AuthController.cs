using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BffServer.Services;

namespace BffServer.Controllers;

[AllowAnonymous]
[Route("auth")]
public class AuthController : Controller
{
    private readonly ILogger<AuthController> _logger;
    private readonly ITenantService _tenantService;

    public AuthController(
        ILogger<AuthController> logger,
        ITenantService tenantService)
    {
        _logger = logger;
        _tenantService = tenantService;
    }

    [HttpGet("login")]
    public IActionResult Login([FromQuery] string? returnUrl = null)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var reactUrl = GetTenantReactUrl();

        _logger.LogInformation("Custom login endpoint hit for tenant {TenantId} with returnUrl: {ReturnUrl}",
            tenantId, returnUrl);

        if (User?.Identity?.IsAuthenticated == true)
        {
            _logger.LogInformation("User already authenticated, redirecting to {ReactUrl}", reactUrl);
            return Redirect(reactUrl);
        }

        var properties = new AuthenticationProperties
        {
            RedirectUri = reactUrl
        };

        _logger.LogInformation("Initiating login challenge, will redirect to {ReactUrl} after auth", reactUrl);
        return Challenge(properties, "oidc");
    }

    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        _logger.LogInformation("Custom logout endpoint hit for tenant {TenantId}", tenantId);

        if (string.IsNullOrEmpty(tenantId))
        {
            return BadRequest("Unable to determine tenant");
        }

        // Get the ID token from server-side token store
        var idToken = await HttpContext.GetTokenAsync("oidc", "id_token");

        // ✅ FIXED: Use domain instead of GUID
        var reactUri = GetTenantReactUrl();
        _logger.LogInformation("Initiating full logout (BFF + IdentityServer) and redirecting to {ReactUri}", reactUri);

        var properties = new AuthenticationProperties
        {
            RedirectUri = reactUri
        };

        // Add ID token hint if available
        if (!string.IsNullOrEmpty(idToken))
        {
            properties.Parameters.Add("id_token_hint", idToken);
        }

        // Sign out from both cookie and OIDC
        await HttpContext.SignOutAsync("Cookies");
        await HttpContext.SignOutAsync("oidc", properties);

        return new EmptyResult();
    }

    [HttpGet("callback")]
    public IActionResult Callback()
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var reactUrl = GetTenantReactUrl();

        _logger.LogInformation("Auth callback hit for tenant {TenantId}, redirecting to {ReactUrl}",
            tenantId, reactUrl);

        return Redirect(reactUrl);
    }

    // ✅ FIXED: Use domain from TenantService
    private string GetTenantReactUrl()
    {
        var domain = _tenantService.GetCurrentDomain();

        if (!string.IsNullOrEmpty(domain))
        {
            return $"https://{domain}:3000";
        }

        // Fallback to non-tenant URL
        return "https://localhost:3000";
    }
}