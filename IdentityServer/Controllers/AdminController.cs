using IdentityServer.Data;
using IdentityServer.Models;
using IdentityServer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Controllers;

[AllowAnonymous] // Temporary, should be restricted to admin roles in production (Authorize)
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly ITenantManagementService _tenantService;
    private readonly IUserManagementService _userService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;
    private const string ADMIN_TENANT_ID = "1B5E1AA1-0A14-4013-A2C0-9F0DEC2B677B";

    public AdminController(
        ITenantManagementService tenantService,
        IUserManagementService userService,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        ILogger<AdminController> logger)
    {
        _tenantService = tenantService;
        _userService = userService;
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    // Verify admin tenant - helper method
    private bool IsAdminTenant()
    {
        var tenantId = HttpContext.Items["TenantId"]?.ToString();

        if (string.IsNullOrEmpty(tenantId))
        {
            tenantId = HttpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            _logger.LogInformation("TenantId from X-Tenant-Id header: {TenantId}", tenantId ?? "NULL");
        }

        // ⚠️ TEMPORARY: Always allow access for testing
        _logger.LogWarning("⚠️ TEMP BYPASS: Allowing admin access - TenantId={TenantId}", tenantId ?? "NULL");
        return true; // ALWAYS RETURN TRUE FOR NOW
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

    [HttpDelete("tenants/{tenantId}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteTenant(string tenantId)
    {
        var adminUser = User.Identity?.Name ?? "unknown";

        _logger.LogInformation("Admin {AdminUser} attempting to delete tenant {TenantId}", adminUser, tenantId);

        var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
        if (tenant == null)
        {
            return NotFound(new { error = "Tenant not found" });
        }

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
    [AllowAnonymous]
    public async Task<IActionResult> GetTenantByDomain(string domain)
    {
        try
        {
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

    #endregion

    #region Role Management

    [HttpGet("users-with-roles")]
    public async Task<IActionResult> GetUsersWithRoles()
    {
        try
        {
            _logger.LogInformation("GetUsersWithRoles called");

            if (!IsAdminTenant())
            {
                _logger.LogWarning("Unauthorized attempt to access users-with-roles");
                return Forbid();
            }

            _logger.LogInformation("Admin fetching all users with roles");

            var usersWithRoles = await _context.Users
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.UserName,
                    u.TenantId,
                    TenantName = _context.Tenants
                        .Where(t => t.TenantId == u.TenantId)
                        .Select(t => t.Name)
                        .FirstOrDefault(),
                    Roles = _context.UserRoles
                        .Where(ur => ur.UserId == u.Id)
                        .Join(_context.Roles,
                            ur => ur.RoleId,
                            r => r.Id,
                            (ur, r) => r.Name)
                        .ToList()
                })
                .ToListAsync();

            _logger.LogInformation("Successfully retrieved {Count} users", usersWithRoles.Count);
            return Ok(usersWithRoles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ERROR in GetUsersWithRoles: {Message}", ex.Message);
            return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpGet("tenants/{tenantId}/roles")]
    public async Task<IActionResult> GetTenantRoles(string tenantId)
    {
        try
        {
            _logger.LogInformation("GetTenantRoles called for tenant {TenantId}", tenantId);

            if (!IsAdminTenant())
            {
                _logger.LogWarning("Unauthorized attempt to access tenant roles");
                return Forbid();
            }

            var roles = await _context.Roles
                .Where(r => r.TenantId == tenantId)
                .Select(r => new
                {
                    r.Id,
                    r.Name,
                    UserCount = _context.UserRoles.Count(ur => ur.RoleId == r.Id)
                })
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} roles for tenant {TenantId}", roles.Count, tenantId);
            return Ok(roles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting roles for tenant {TenantId}: {Message}", tenantId, ex.Message);
            return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpPost("users/{userId}/assign-role")]
    public async Task<IActionResult> AssignRole(string userId, [FromBody] AssignRoleRequest request)
    {
        try
        {
            _logger.LogInformation("AssignRole called for user {UserId}, role {Role}", userId, request?.RoleName);

            if (!IsAdminTenant())
            {
                _logger.LogWarning("Unauthorized attempt to assign role");
                return Forbid();
            }

            if (request == null || string.IsNullOrEmpty(request.RoleName))
            {
                return BadRequest(new { error = "RoleName is required" });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                return NotFound(new { error = "User not found" });
            }

            // ✅ Find the role in the user's specific tenant
            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == request.RoleName && r.TenantId == user.TenantId);

            if (role == null)
            {
                _logger.LogWarning("Role {Role} not found in tenant {TenantId}", request.RoleName, user.TenantId);
                return BadRequest(new { error = $"Role '{request.RoleName}' not found in user's tenant" });
            }

            // ✅ Remove all current role assignments for this user (direct database access)
            var currentUserRoles = await _context.UserRoles
                .Where(ur => ur.UserId == user.Id)
                .ToListAsync();

            if (currentUserRoles.Any())
            {
                _context.UserRoles.RemoveRange(currentUserRoles);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Removed {Count} existing roles from user {UserId}", currentUserRoles.Count, userId);
            }

            // ✅ Add the new role assignment (direct database access)
            var userRole = new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = role.Id
            };

            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully assigned role {Role} to user {Email}", request.RoleName, user.Email);

            return Ok(new
            {
                message = $"User '{user.Email}' assigned to role '{request.RoleName}'",
                userId = user.Id,
                email = user.Email,
                newRole = request.RoleName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning role: {Message}", ex.Message);
            return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpPost("tenants/{tenantId}/create-default-roles")]
    public async Task<IActionResult> CreateDefaultRoles(string tenantId)
    {
        try
        {
            _logger.LogInformation("CreateDefaultRoles called for tenant {TenantId}", tenantId);

            if (!IsAdminTenant())
            {
                _logger.LogWarning("Unauthorized attempt to create default roles");
                return Forbid();
            }

            var existingRoles = await _context.Roles
                .Where(r => r.TenantId == tenantId)
                .Select(r => r.Name)
                .ToListAsync();

            var rolesToCreate = new[] { "Admin", "User", "Manager" }
                .Where(r => !existingRoles.Contains(r))
                .ToList();

            if (!rolesToCreate.Any())
            {
                _logger.LogInformation("All default roles already exist for tenant {TenantId}", tenantId);
                return Ok(new { message = "Roles already exist", existingRoles });
            }

            foreach (var roleName in rolesToCreate)
            {
                var role = new ApplicationRole
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = roleName,
                    NormalizedName = roleName.ToUpper(),
                    TenantId = tenantId,
                    ConcurrencyStamp = Guid.NewGuid().ToString()
                };
                _context.Roles.Add(role);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Created roles {Roles} for tenant {TenantId}",
                string.Join(", ", rolesToCreate), tenantId);

            return Ok(new
            {
                message = "Default roles created successfully",
                createdRoles = rolesToCreate,
                tenantId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating default roles: {Message}", ex.Message);
            return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpPost("tenants/{tenantId}/roles")]
    public async Task<IActionResult> CreateCustomRole(string tenantId, [FromBody] CreateRoleRequest request)
    {
        try
        {
            _logger.LogInformation("CreateCustomRole called for tenant {TenantId}, role {RoleName}", tenantId, request?.RoleName);

            if (!IsAdminTenant())
            {
                _logger.LogWarning("Unauthorized attempt to create custom role");
                return Forbid();
            }

            if (request == null || string.IsNullOrEmpty(request.RoleName))
            {
                return BadRequest(new { error = "RoleName is required" });
            }

            // Validate role name
            if (request.RoleName.Length < 2 || request.RoleName.Length > 50)
            {
                return BadRequest(new { error = "Role name must be between 2 and 50 characters" });
            }

            // Check if role already exists for this tenant
            var roleExists = await _context.Roles
                .AnyAsync(r => r.Name == request.RoleName && r.TenantId == tenantId);

            if (roleExists)
            {
                return BadRequest(new { error = $"Role '{request.RoleName}' already exists in this tenant" });
            }

            // Create the role
            var role = new ApplicationRole
            {
                Id = Guid.NewGuid().ToString(),
                Name = request.RoleName,
                NormalizedName = request.RoleName.ToUpper(),
                TenantId = tenantId,
                ConcurrencyStamp = Guid.NewGuid().ToString()
            };

            _context.Roles.Add(role);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created custom role {RoleName} for tenant {TenantId}", request.RoleName, tenantId);

            return Ok(new
            {
                message = $"Role '{request.RoleName}' created successfully",
                role = new
                {
                    role.Id,
                    role.Name,
                    UserCount = 0
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating custom role: {Message}", ex.Message);
            return StatusCode(500, new { error = ex.Message });
        }
    }

    #endregion
}

// Request DTOs
public class AssignRoleRequest
{
    public string RoleName { get; set; } = string.Empty;
}
public class CreateRoleRequest
{
    public string RoleName { get; set; } = string.Empty;
}