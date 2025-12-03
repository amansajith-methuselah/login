using IdentityServer.Data;

namespace IdentityServer.Services;

public interface ITenantService
{
    string? GetCurrentTenantId();
    string? GetCurrentDomain();
    void SetCurrentTenant(string tenantId);
    void SetCurrentDomain(string domain);
    Task<Tenant?> GetTenantByIdAsync(string tenantId);
    Task<Tenant?> GetTenantByDomainAsync(string domain);
}