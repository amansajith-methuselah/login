using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using IdentityServer.Data;
using IdentityServer.Services;

namespace IdentityServer.Services;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ITenantConnectionResolver _tenantConnectionResolver;
    private readonly ILogger<UserManagementService> _logger;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        IConfiguration configuration,
        ITenantConnectionResolver tenantConnectionResolver,
        ILogger<UserManagementService> logger)
    {
        _userManager = userManager;
        _context = context;
        _configuration = configuration;
        _tenantConnectionResolver = tenantConnectionResolver;
        _logger = logger;
    }

    public async Task<List<ApplicationUser>> GetTenantUsersAsync(string tenantId)
    {
        try
        {
            _logger.LogInformation("Getting users for tenant {TenantId}", tenantId);

            // 1. Get tenant configuration from shared database
            var tenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);

            if (tenant == null)
            {
                _logger.LogWarning("Tenant {TenantId} not found", tenantId);
                return new List<ApplicationUser>();
            }

            // 2. Determine which database to query
            string connectionString;
            if (tenant.DatabaseMode == "Dedicated" && !string.IsNullOrEmpty(tenant.ConnectionString))
            {
                connectionString = tenant.ConnectionString;
                _logger.LogInformation("Using DEDICATED database for tenant {TenantId}", tenantId);
            }
            else
            {
                connectionString = _configuration.GetConnectionString("DefaultConnection")!;
                _logger.LogInformation("Using SHARED database for tenant {TenantId}", tenantId);
            }

            // 3. Create DbContext with correct connection
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var tenantDbContext = new ApplicationDbContext(optionsBuilder.Options);

            // 4. Query users from correct database
            var users = await tenantDbContext.Users
                .Where(u => u.TenantId == tenantId)
                .OrderBy(u => u.UserName)
                .ToListAsync();

            _logger.LogInformation("Found {Count} users for tenant {TenantId} in {DatabaseMode} database",
                users.Count, tenantId, tenant.DatabaseMode);

            return users;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users for tenant {TenantId}", tenantId);
            return new List<ApplicationUser>();
        }
    }

    public async Task<(bool Success, string? Error)> DeleteUserAsync(string userId, string tenantId)
    {
        try
        {
            _logger.LogInformation("Deleting user {UserId} from tenant {TenantId}", userId, tenantId);

            // 1. Get tenant configuration
            var tenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);

            if (tenant == null)
            {
                return (false, "Tenant not found");
            }

            // 2. Determine which database to use
            string connectionString;
            if (tenant.DatabaseMode == "Dedicated" && !string.IsNullOrEmpty(tenant.ConnectionString))
            {
                connectionString = tenant.ConnectionString;
                _logger.LogInformation("Using DEDICATED database for tenant {TenantId}", tenantId);
            }
            else
            {
                connectionString = _configuration.GetConnectionString("DefaultConnection")!;
                _logger.LogInformation("Using SHARED database for tenant {TenantId}", tenantId);
            }

            // 3. Create DbContext with correct connection
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var tenantDbContext = new ApplicationDbContext(optionsBuilder.Options);

            // 4. Find and delete user from correct database
            var user = await tenantDbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);

            if (user == null)
            {
                return (false, "User not found in tenant database");
            }

            tenantDbContext.Users.Remove(user);
            await tenantDbContext.SaveChangesAsync();

            _logger.LogInformation("User {UserId} deleted from tenant {TenantId} ({DatabaseMode} database)",
                userId, tenantId, tenant.DatabaseMode);

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId} from tenant {TenantId}", userId, tenantId);
            return (false, $"Error deleting user: {ex.Message}");
        }
    }

    public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
    {
        try
        {
            // For GetUserById, we need to search across all databases
            // First try shared database
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user != null)
            {
                return user;
            }

            // If not found, check dedicated databases
            var dedicatedTenants = await _context.Tenants
                .Where(t => t.DatabaseMode == "Dedicated" && !string.IsNullOrEmpty(t.ConnectionString))
                .ToListAsync();

            foreach (var tenant in dedicatedTenants)
            {
                var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
                optionsBuilder.UseSqlServer(tenant.ConnectionString!);

                using var tenantDbContext = new ApplicationDbContext(optionsBuilder.Options);
                user = await tenantDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

                if (user != null)
                {
                    return user;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user {UserId}", userId);
            return null;
        }
    }
}