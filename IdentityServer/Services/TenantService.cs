using IdentityServer.Data;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Services;

public class TenantService : ITenantService
{
    private string? _currentTenantId;
    private string? _currentDomain;
    private readonly IServiceProvider _serviceProvider;

    public TenantService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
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

    public async Task<Tenant?> GetTenantByIdAsync(string tenantId)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await dbContext.Tenants
            .Where(t => t.TenantId == tenantId && t.IsActive)
            .FirstOrDefaultAsync();
    }

    public async Task<Tenant?> GetTenantByDomainAsync(string domain)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var normalizedDomain = domain.ToLowerInvariant();

        return await dbContext.Tenants
            .Where(t => t.Domain.ToLower() == normalizedDomain && t.IsActive)
            .FirstOrDefaultAsync();
    }
}