using IdentityServer.Data;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Services;

public class TenantService : ITenantService
{
    private string? _currentTenantId;
    private string? _currentDomain;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    public TenantService(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    public string? GetCurrentTenantId() => _currentTenantId;
    public string? GetCurrentDomain() => _currentDomain;

    public void SetCurrentTenant(string tenantId)
    {
        _currentTenantId = tenantId;
    }

    public void SetCurrentDomain(string domain)
    {
        _currentDomain = domain;
    }

    // ✅ FIXED: Always query Tenants table from SHARED database
    public async Task<Tenant?> GetTenantByIdAsync(string tenantId)
    {
        // Create DbContext with SHARED database connection
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(_configuration.GetConnectionString("DefaultConnection"));

        using var sharedDbContext = new ApplicationDbContext(optionsBuilder.Options);

        return await sharedDbContext.Tenants
            .Where(t => t.TenantId == tenantId && t.IsActive)
            .FirstOrDefaultAsync();
    }

    // ✅ FIXED: Always query Tenants table from SHARED database
    public async Task<Tenant?> GetTenantByDomainAsync(string domain)
    {
        // Create DbContext with SHARED database connection
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(_configuration.GetConnectionString("DefaultConnection"));

        using var sharedDbContext = new ApplicationDbContext(optionsBuilder.Options);

        var normalizedDomain = domain.ToLowerInvariant();

        return await sharedDbContext.Tenants
            .Where(t => t.Domain.ToLower() == normalizedDomain && t.IsActive)
            .FirstOrDefaultAsync();
    }
}