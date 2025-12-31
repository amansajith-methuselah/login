using IdentityServer.Data;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Services;

public class RoleSeedingService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RoleSeedingService> _logger;

    public RoleSeedingService(
        ApplicationDbContext context,
        ILogger<RoleSeedingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedRolesForAllTenantsAsync()
    {
        try
        {
            // Get all active tenants
            var tenants = await _context.Tenants
                .Where(t => t.IsActive)
                .ToListAsync();

            _logger.LogInformation("Found {Count} tenants to seed roles for", tenants.Count);

            foreach (var tenant in tenants)
            {
                await SeedRolesForTenantAsync(tenant.TenantId);
            }

            _logger.LogInformation("Role seeding completed for all tenants");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding roles for all tenants");
            throw;
        }
    }

    public async Task SeedRolesForTenantAsync(string tenantId)
    {
        try
        {
            _logger.LogInformation("Seeding roles for tenant {TenantId}", tenantId);

            // Check which roles already exist for this tenant
            var existingRoles = await _context.Roles
                .Where(r => r.TenantId == tenantId)
                .Select(r => r.Name)
                .ToListAsync();

            var defaultRoles = new[] { "Admin", "Manager", "User" };

            var rolesToCreate = defaultRoles
                .Where(r => !existingRoles.Contains(r))
                .ToList();

            if (!rolesToCreate.Any())
            {
                _logger.LogInformation("All default roles already exist for tenant {TenantId}", tenantId);
                return;
            }

            // Create missing roles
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
                _logger.LogInformation("Created role {RoleName} for tenant {TenantId}", roleName, tenantId);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully seeded {Count} roles for tenant {TenantId}",
                rolesToCreate.Count, tenantId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding roles for tenant {TenantId}", tenantId);
            throw;
        }
    }
}