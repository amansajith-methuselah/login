using IdentityServer.Data;

namespace IdentityServer.Services;

public interface ITenantManagementService
{
    Task<(bool Success, string? Error, Tenant? Tenant)> CreateTenantAsync(
    string name,
    string domain,
    string? logoUrl,
    string? primaryColor,
    string databaseMode,
    string? connectionString,
    string createdBy);

    Task<(bool Success, string? Error)> UpdateTenantAsync(
        string tenantId,
        string name,
        bool isActive,
        string modifiedBy);

    Task<(bool Success, string? Error)> DeleteTenantAsync(string tenantId);
    Task<List<Tenant>> GetAllTenantsAsync();
    Task<Tenant?> GetTenantByIdAsync(string tenantId);
    Task<int> GetTenantUserCountAsync(string tenantId);
}