namespace IdentityServer.Services;

public interface IDatabaseProvisioningService
{
    Task<bool> CreateDedicatedDatabaseAsync(string tenantId, string connectionString);
    Task<bool> ValidateConnectionStringAsync(string connectionString);
    Task<bool> RunMigrationsAsync(string connectionString);
}