using IdentityServer.Data;
using IdentityServer.Models;
using IdentityServer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.Metrics;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;

namespace IdentityServer.Controllers;

[AllowAnonymous] // Temporary, should be restricted to admin roles in production (Authorize)
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly ITenantManagementService _tenantService;
    private readonly IUserManagementService _userService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        ITenantManagementService tenantService,
        IUserManagementService userService,
        ILogger<AdminController> logger)
    {
        _tenantService = tenantService;
        _userService = userService;
        _logger = logger;
    }

    #region Tenant Management

    [HttpGet("tenants")]
    public async Task<IActionResult> GetAllTenants()
    {
        try
        {
            var tenants = await _tenantService.GetAllTenantsAsync();

            var response = new List<object>();
            foreach (var tenant in tenants)
            {
                var userCount = await _tenantService.GetTenantUserCountAsync(tenant.TenantId);
                response.Add(new
                {
                    tenant.Id,
                    tenant.TenantId,
                    tenant.Name,
                    tenant.Domain,
                    tenant.LogoUrl,
                    tenant.PrimaryColor,
                    tenant.DatabaseMode,
                    tenant.DatabaseCreated,
                    tenant.IsActive,
                    tenant.CreatedAt,
                    tenant.UpdatedAt,
                    tenant.LastModified,
                    tenant.CreatedBy,
                    tenant.ModifiedBy,
                    UserCount = userCount
                });
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all tenants");
            return StatusCode(500, new { error = "Failed to retrieve tenants" });
        }
    }

    [HttpGet("tenants/{tenantId}")]
    public async Task<IActionResult> GetTenant(string tenantId)
    {
        try
        {
            var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
            if (tenant == null)
            {
                return NotFound(new { error = "Tenant not found" });
            }

            var userCount = await _tenantService.GetTenantUserCountAsync(tenantId);

            return Ok(new
            {
                tenant.Id,
                tenant.TenantId,
                tenant.Name,
                tenant.Domain,
                tenant.LogoUrl,
                tenant.PrimaryColor,
                tenant.DatabaseMode,
                tenant.DatabaseCreated,
                tenant.IsActive,
                tenant.CreatedAt,
                tenant.UpdatedAt,
                tenant.LastModified,
                tenant.CreatedBy,
                tenant.ModifiedBy,
                UserCount = userCount
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tenant {TenantId}", tenantId);
            return StatusCode(500, new { error = "Failed to retrieve tenant" });
        }
    }

    [HttpPost("tenants")]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantRequest request)
    {
        try
        {
            _logger.LogInformation("CreateTenant called with Name: {Name}, Domain: {Domain}",
                request?.Name ?? "NULL",
                request?.Domain ?? "NULL");

            if (request == null)
            {
                _logger.LogError("Request body is null");
                return BadRequest(new { error = "Request body is required" });
            }

            // ✅ REMOVED: TenantId validation (auto-generated now)

            if (string.IsNullOrEmpty(request.Name))
            {
                return BadRequest(new { error = "Name is required" });
            }

            if (string.IsNullOrEmpty(request.Domain))
            {
                return BadRequest(new { error = "Domain is required" });
            }

            var adminUser = User.Identity?.Name ?? "system";

            var (success, error, tenant) = await _tenantService.CreateTenantAsync(
                request.Name, request.Domain,
                request.LogoUrl, request.PrimaryColor,
                request.DatabaseMode, request.ConnectionString, adminUser);

            if (!success)
            {
                return BadRequest(new { error });
            }

            // ✅ Use tenant.TenantId (auto-generated) instead of request.TenantId
            _logger.LogInformation("Tenant {TenantId} created successfully by {AdminUser}", tenant!.TenantId, adminUser);

            return CreatedAtAction(
                nameof(GetTenant),
                new { tenantId = tenant.TenantId },
                new
                {
                    tenant.Id,
                    tenant.TenantId,
                    tenant.Name,
                    tenant.Domain,
                    tenant.LogoUrl,
                    tenant.PrimaryColor,
                    tenant.DatabaseMode,
                    tenant.DatabaseCreated,
                    tenant.IsActive,
                    tenant.CreatedAt,
                    tenant.UpdatedAt,
                    tenant.CreatedBy,
                    tenant.ModifiedBy
                }
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating tenant");
            return StatusCode(500, new { error = $"Failed to create tenant: {ex.Message}" });
        }
    }

    [HttpPut("tenants/{tenantId}")]
    public async Task<IActionResult> UpdateTenant(string tenantId, [FromBody] UpdateTenantRequest request)
    {
        try
        {
            // TODO: Get actual admin user from claims
            var adminUser = User.Identity?.Name ?? "system";

            var (success, error) = await _tenantService.UpdateTenantAsync(
                tenantId,
                request.Name,
                request.IsActive,
                adminUser
            );

            if (!success)
            {
                return BadRequest(new { error });
            }

            _logger.LogInformation("Tenant {TenantId} updated successfully by {AdminUser}", tenantId, adminUser);

            return Ok(new { message = "Tenant updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating tenant {TenantId}", tenantId);
            return StatusCode(500, new { error = "Failed to update tenant" });
        }
    }

    #endregion

    #region User Management

    [HttpGet("tenants/{tenantId}/users")]
    public async Task<IActionResult> GetTenantUsers(string tenantId)
    {
        try
        {
            var users = await _userService.GetTenantUsersAsync(tenantId);

            var response = users.Select(u => new
            {
                u.Id,
                u.UserName,
                u.Email,
                u.PhoneNumber,
                u.EmailConfirmed,
                u.PhoneNumberConfirmed,
                IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                u.LockoutEnd,
                u.AccessFailedCount,
                u.TenantId
            }).ToList();

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users for tenant {TenantId}", tenantId);
            return StatusCode(500, new { error = "Failed to retrieve users" });
        }
    }

    [HttpDelete("tenants/{tenantId}/users/{userId}")]
    public async Task<IActionResult> DeleteUser(string tenantId, string userId)
    {
        try
        {
            var (success, error) = await _userService.DeleteUserAsync(userId, tenantId);

            if (!success)
            {
                return BadRequest(new { error });
            }

            _logger.LogInformation("User {UserId} deleted from tenant {TenantId}", userId, tenantId);

            return Ok(new { message = "User deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId} from tenant {TenantId}", userId, tenantId);
            return StatusCode(500, new { error = "Failed to delete user" });
        }
    }

    [HttpGet("tenants/by-domain/{domain}")]
    [AllowAnonymous] // Public endpoint so React can fetch it
    public async Task<IActionResult> GetTenantByDomain(string domain)
    {
        try
        {
            // Find tenant by domain
            var tenant = await _tenantService.GetAllTenantsAsync();
            var matchedTenant = tenant.FirstOrDefault(t =>
                t.Domain.Equals(domain, StringComparison.OrdinalIgnoreCase));

            if (matchedTenant == null)
            {
                return NotFound(new { error = "Tenant not found for this domain" });
            }

            return Ok(new
            {
                matchedTenant.TenantId,
                matchedTenant.Name,
                matchedTenant.Domain,
                matchedTenant.LogoUrl,
                matchedTenant.PrimaryColor
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tenant by domain {Domain}", domain);
            return StatusCode(500, new { error = "Failed to retrieve tenant information" });
        }
    }

    [HttpDelete("tenants/{tenantId}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteTenant(string tenantId)
    {
        var adminUser = User.Identity?.Name ?? "unknown";

        _logger.LogInformation("Admin {AdminUser} attempting to delete tenant {TenantId}", adminUser, tenantId);

        // Prevent deleting admin tenant
        var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
        if (tenant == null)
        {
            return NotFound(new { error = "Tenant not found" });
        }

        // Check if it's admin tenant (by domain)
        if (tenant.Domain.Contains("admin", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Cannot delete admin tenant" });
        }

        var (success, error) = await _tenantService.DeleteTenantAsync(tenantId);

        if (success)
        {
            _logger.LogInformation("Tenant {TenantId} deleted successfully by {AdminUser}", tenantId, adminUser);
            return Ok(new { message = "Tenant deleted successfully" });
        }

        _logger.LogError("Failed to delete tenant {TenantId}: {Error}", tenantId, error);
        return BadRequest(new { error });
    }
    #endregion
}