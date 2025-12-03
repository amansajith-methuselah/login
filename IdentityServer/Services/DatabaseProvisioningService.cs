using Microsoft.EntityFrameworkCore;
using IdentityServer.Data;

namespace IdentityServer.Services;

public class DatabaseProvisioningService : IDatabaseProvisioningService
{
    private readonly ILogger<DatabaseProvisioningService> _logger;
    private readonly IConfiguration _configuration;

    public DatabaseProvisioningService(
        ILogger<DatabaseProvisioningService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<bool> CreateDedicatedDatabaseAsync(string tenantId, string connectionString)
    {
        try
        {
            _logger.LogInformation("Creating dedicated database for tenant {TenantId}", tenantId);

            // Validate connection string first
            if (!await ValidateConnectionStringAsync(connectionString))
            {
                _logger.LogError("Invalid connection string for tenant {TenantId}", tenantId);
                return false;
            }

            // Create DbContext with tenant-specific connection string
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var context = new ApplicationDbContext(optionsBuilder.Options);

            // Create database if it doesn't exist
            await context.Database.EnsureCreatedAsync();

            _logger.LogInformation("Database created successfully for tenant {TenantId}", tenantId);

            // Run migrations
            return await RunMigrationsAsync(connectionString);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating dedicated database for tenant {TenantId}", tenantId);
            return false;
        }
    }

    public async Task<bool> ValidateConnectionStringAsync(string connectionString)
    {
        try
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var context = new ApplicationDbContext(optionsBuilder.Options);

            // Try to open connection
            await context.Database.CanConnectAsync();

            _logger.LogInformation("Connection string validation successful");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Connection string validation failed: {Error}", ex.Message);
            return false;
        }
    }

    public async Task<bool> RunMigrationsAsync(string connectionString)
    {
        try
        {
            _logger.LogInformation("Running migrations on dedicated database");

            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var context = new ApplicationDbContext(optionsBuilder.Options);

            // Apply all pending migrations
            await context.Database.MigrateAsync();

            _logger.LogInformation("Migrations completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running migrations: {Error}", ex.Message);
            return false;
        }
    }
}