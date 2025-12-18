using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace BffServer.Controllers;

[AllowAnonymous] // TODO: Add proper admin authorization policy(change to Authorize in production)
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<AdminController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    private string GetIdentityServerUrl()
    {
        // Get IdentityServer URL from configuration
        return _configuration["IdentityServer:Authority"] ?? "https://localhost:7140";
    }

    private async Task<IActionResult> ProxyToIdentityServerAsync(
    HttpMethod method,
    string endpoint,
    object? body = null)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var identityServerUrl = GetIdentityServerUrl();
            var requestUrl = $"{identityServerUrl}/api/admin/{endpoint}";

            _logger.LogInformation("Proxying {Method} request to {Url}", method, requestUrl);

            var request = new HttpRequestMessage(method, requestUrl);

            // Add authentication token if available
            var accessToken = await HttpContext.GetTokenAsync("access_token");
            if (!string.IsNullOrEmpty(accessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            // Pass TenantId as header
            var tenantId = HttpContext.Items["TenantId"]?.ToString();

            // ⚠️ TEMPORARY: If no tenant, use admin tenant for testing
            if (string.IsNullOrEmpty(tenantId))
            {
                tenantId = "1B5E1AA1-0A14-4013-A2C0-9F0DEC2B677B"; // Admin tenant
                _logger.LogWarning("⚠️ TEMP: No TenantId found, using admin tenant for testing");
            }

            request.Headers.Add("X-Tenant-Id", tenantId);
            _logger.LogInformation("Added X-Tenant-Id header: {TenantId}", tenantId);

            // Add body if provided
            if (body != null && (method == HttpMethod.Post || method == HttpMethod.Put))
            {
                request.Content = JsonContent.Create(body);
            }

            var response = await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("IdentityServer returned error: {StatusCode} - {Content}",
                    response.StatusCode, errorContent);
                return StatusCode((int)response.StatusCode, errorContent);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error proxying request to IdentityServer");
            return StatusCode(500, new { error = "Failed to communicate with IdentityServer" });
        }
    }

    #region Tenant Management

    [HttpGet("tenants")]
    public async Task<IActionResult> GetAllTenants()
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Get, "tenants");
    }

    [HttpGet("tenants/{tenantId}")]
    public async Task<IActionResult> GetTenant(string tenantId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Get, $"tenants/{tenantId}");
    }

    [HttpPost("tenants")]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantDto request)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Post, "tenants", request);
    }

    [HttpPut("tenants/{tenantId}")]
    public async Task<IActionResult> UpdateTenant(string tenantId, [FromBody] UpdateTenantDto request)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Put, $"tenants/{tenantId}", request);
    }

    [HttpDelete("tenants/{tenantId}")]
    public async Task<IActionResult> DeleteTenant(string tenantId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Delete, $"tenants/{tenantId}");
    }

    #endregion

    #region User Management

    [HttpGet("tenants/{tenantId}/users")]
    public async Task<IActionResult> GetTenantUsers(string tenantId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Get, $"tenants/{tenantId}/users");
    }

    [HttpDelete("tenants/{tenantId}/users/{userId}")]
    public async Task<IActionResult> DeleteUser(string tenantId, string userId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Delete, $"tenants/{tenantId}/users/{userId}");
    }

    #endregion

    #region Role Management

    [HttpGet("users-with-roles")]
    public async Task<IActionResult> GetUsersWithRoles()
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Get, "users-with-roles");
    }

    [HttpGet("tenants/{tenantId}/roles")]
    public async Task<IActionResult> GetTenantRoles(string tenantId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Get, $"tenants/{tenantId}/roles");
    }

    [HttpPost("users/{userId}/assign-role")]
    public async Task<IActionResult> AssignRole(string userId, [FromBody] AssignRoleDto request)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Post, $"users/{userId}/assign-role", request);
    }

    [HttpPost("tenants/{tenantId}/create-default-roles")]
    public async Task<IActionResult> CreateDefaultRoles(string tenantId)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Post, $"tenants/{tenantId}/create-default-roles");
    }

    [HttpPost("tenants/{tenantId}/roles")]
    public async Task<IActionResult> CreateCustomRole(string tenantId, [FromBody] CreateRoleDto request)
    {
        return await ProxyToIdentityServerAsync(HttpMethod.Post, $"tenants/{tenantId}/roles", request);
    }
    #endregion
}

// DTOs
public class CreateTenantDto
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public string DatabaseMode { get; set; } = "Shared";
    public string? ConnectionString { get; set; }
}

public class UpdateTenantDto
{
    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public bool IsActive { get; set; }
}

public class AssignRoleDto
{
    public string RoleName { get; set; } = string.Empty;
}

public class CreateRoleDto
{
    public string RoleName { get; set; } = string.Empty;
}