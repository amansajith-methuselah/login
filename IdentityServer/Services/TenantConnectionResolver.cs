using IdentityServer.Data;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Services;

public interface ITenantConnectionResolver
{
    Task<string> GetConnectionStringAsync(string tenantId);
}

public class TenantConnectionResolver : ITenantConnectionResolver
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<TenantConnectionResolver> _logger;

    public TenantConnectionResolver(
        IConfiguration configuration,
        ILogger<TenantConnectionResolver> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> GetConnectionStringAsync(string tenantId)
    {
        var defaultConnection = _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        // ✅ CRITICAL: Create DbContext directly with default connection to avoid circular dependency
        // Tenant metadata is ALWAYS stored in the shared database
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(defaultConnection);

        using (var context = new ApplicationDbContext(optionsBuilder.Options, null, null, null, null))
        {
            var tenant = await context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.IsActive);

            if (tenant != null && tenant.DatabaseMode == "Dedicated" && !string.IsNullOrEmpty(tenant.ConnectionString))
            {
                _logger.LogInformation("Resolved DEDICATED database for tenant {TenantId} - {DatabaseMode}",
                    tenantId, tenant.DatabaseMode);
                return tenant.ConnectionString;
            }
        }

        _logger.LogDebug("Using SHARED database for tenant {TenantId}", tenantId);
        return defaultConnection;
    }
}