using BffServer.Data;
using Microsoft.EntityFrameworkCore;

namespace BffServer.Services;

public interface ITenantService
{
    void SetCurrentTenant(string tenantId);
    void SetCurrentDomain(string domain);
    string? GetCurrentTenantId();
    string? GetCurrentDomain();
    string GetTenantAuthority(string tenantId);
    string GetTenantClientId(string tenantId);
}

public class TenantService : ITenantService
{
    private readonly BffDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TenantService> _logger;

    private string? _currentTenantId;
    private string? _currentDomain;

    public TenantService(
        BffDbContext dbContext,
        IConfiguration configuration,
        ILogger<TenantService> logger)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
    }

    public void SetCurrentTenant(string tenantId)
    {
        _currentTenantId = tenantId;
    }

    public void SetCurrentDomain(string domain)
    {
        _currentDomain = domain;
    }

    public string? GetCurrentTenantId()
    {
        return _currentTenantId;
    }

    public string? GetCurrentDomain()
    {
        return _currentDomain;
    }

    public string GetTenantAuthority(string tenantId)
    {
        // ✅ CRITICAL FIX: Return tenant-specific subdomain URL
        if (!string.IsNullOrEmpty(_currentDomain))
        {
            var authority = $"https://{_currentDomain}:7140";
            _logger.LogInformation("GetTenantAuthority for {TenantId}: {Authority}", tenantId, authority);
            return authority;
        }

        // Fallback: Query database for tenant domain
        var tenant = _dbContext.Tenants
            .FirstOrDefault(t => t.TenantId == tenantId && t.IsActive);

        if (tenant != null && !string.IsNullOrEmpty(tenant.Domain))
        {
            var authority = $"https://{tenant.Domain}:7140";
            _logger.LogInformation("GetTenantAuthority (from DB) for {TenantId}: {Authority}", tenantId, authority);
            return authority;
        }

        // Last resort fallback
        var defaultAuthority = _configuration["AppSettings:IdentityServerUrl"] ?? "https://localhost:7140";
        _logger.LogWarning("GetTenantAuthority: No domain found for {TenantId}, using default: {Authority}",
            tenantId, defaultAuthority);
        return defaultAuthority;
    }

    public string GetTenantClientId(string tenantId)
    {
        // Query database for tenant-specific ClientId
        var tenant = _dbContext.Tenants
            .FirstOrDefault(t => t.TenantId == tenantId && t.IsActive);

        if (tenant != null && !string.IsNullOrEmpty(tenant.ClientId))
        {
            _logger.LogInformation("GetTenantClientId for {TenantId}: {ClientId}", tenantId, tenant.ClientId);
            return tenant.ClientId;
        }

        // Fallback to constructing ClientId from tenantId
        var clientId = $"{tenantId}-bff-client";
        _logger.LogWarning("GetTenantClientId: No ClientId in DB for {TenantId}, using: {ClientId}",
            tenantId, clientId);
        return clientId;
    }
}