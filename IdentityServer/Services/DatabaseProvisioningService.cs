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
            _logger.LogInformation("Setting up dedicated database for tenant {TenantId}", tenantId);

            // ✅ Step 1: Validate connection string
            if (!await ValidateConnectionStringAsync(connectionString))
            {
                _logger.LogError("Invalid connection string for tenant {TenantId}", tenantId);
                return false;
            }

            _logger.LogInformation("Connection string validated successfully for tenant {TenantId}", tenantId);

            // ✅ Step 2: Check if database already exists
            if (!await DatabaseExistsAsync(connectionString))
            {
                _logger.LogError("Database does not exist for tenant {TenantId}. Please create the database manually first.", tenantId);
                return false;
            }

            _logger.LogInformation("Database exists, proceeding with migrations for tenant {TenantId}", tenantId);

            // ✅ Step 3: ONLY run migrations on existing database
            _logger.LogInformation("Running migrations on existing database for tenant {TenantId}", tenantId);
            return await RunMigrationsAsync(connectionString);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting up dedicated database for tenant {TenantId}", tenantId);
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

    // ✅ NEW: Check if database exists without trying to create it
    private async Task<bool> DatabaseExistsAsync(string connectionString)
    {
        try
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var context = new ApplicationDbContext(optionsBuilder.Options);

            // ✅ This checks existence WITHOUT creating the database
            var exists = await context.Database.CanConnectAsync();

            if (!exists)
            {
                _logger.LogWarning("Database does not exist");
                return false;
            }

            _logger.LogInformation("Database exists");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking database existence: {Error}", ex.Message);
            return false;
        }
    }

    public async Task<bool> RunMigrationsAsync(string connectionString)
    {
        try
        {
            _logger.LogInformation("Running migrations on database");

            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var context = new ApplicationDbContext(optionsBuilder.Options);

            // ✅ Get pending migrations count
            var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
            var pendingCount = pendingMigrations.Count();

            if (pendingCount == 0)
            {
                _logger.LogInformation("No pending migrations found");
                return true;
            }

            _logger.LogInformation("Found {Count} pending migrations, applying now...", pendingCount);

            // ✅ Apply all pending migrations (ONLY if database already exists)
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