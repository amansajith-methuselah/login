using Microsoft.EntityFrameworkCore;
using IdentityServer.Data;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Client = Duende.IdentityServer.EntityFramework.Entities.Client;
using ClientSecret = Duende.IdentityServer.EntityFramework.Entities.ClientSecret;
using ClientGrantType = Duende.IdentityServer.EntityFramework.Entities.ClientGrantType;
using ClientRedirectUri = Duende.IdentityServer.EntityFramework.Entities.ClientRedirectUri;
using ClientPostLogoutRedirectUri = Duende.IdentityServer.EntityFramework.Entities.ClientPostLogoutRedirectUri;
using ClientScope = Duende.IdentityServer.EntityFramework.Entities.ClientScope;
using ClientCorsOrigin = Duende.IdentityServer.EntityFramework.Entities.ClientCorsOrigin;

namespace IdentityServer.Services;

public class TenantManagementService : ITenantManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly ConfigurationDbContext _configContext;
    private readonly IDatabaseProvisioningService _dbProvisioningService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TenantManagementService> _logger;

    public TenantManagementService(
        ApplicationDbContext context,
        ConfigurationDbContext configContext,
        IDatabaseProvisioningService dbProvisioningService,
        IConfiguration configuration,
        ILogger<TenantManagementService> logger)
    {
        _context = context;
        _configContext = configContext;
        _dbProvisioningService = dbProvisioningService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Success, string? Error, Tenant? Tenant)> CreateTenantAsync(
    string name,
    string domain,
    string? logoUrl,
    string? primaryColor,
    string databaseMode,
    string? connectionString,
    string createdBy)
    {
        // ✅ Declare tenantId at method level so it's available in catch block
        string tenantId = string.Empty;

        try
        {
            // ✅ AUTO-GENERATE GUID FOR TENANTID
            tenantId = Guid.NewGuid().ToString();

            // ✅ Use domain as provided (no .localhost appending for custom domains)
            var normalizedDomain = domain.Trim().ToLowerInvariant();

            _logger.LogInformation(
                "Creating tenant with auto-generated TenantId: {TenantId}, Domain: {Domain}",
                tenantId, normalizedDomain);

            // Validate tenant doesn't already exist
            var existingTenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);
            if (existingTenant != null)
            {
                return (false, "Tenant with this ID already exists", null);
            }

            // Validate domain name is unique (use normalized domain)
            var existingDomain = await _context.Tenants
                .FirstOrDefaultAsync(t => t.Domain == normalizedDomain);
            if (existingDomain != null)
            {
                return (false, "Domain name is already in use", null);
            }

            // If dedicated database mode, validate and create database
            bool databaseCreated = false;
            if (databaseMode == "Dedicated")
            {
                if (string.IsNullOrEmpty(connectionString))
                {
                    return (false, "Connection string is required for dedicated database mode", null);
                }

                // Validate connection string
                if (!await _dbProvisioningService.ValidateConnectionStringAsync(connectionString))
                {
                    return (false, "Invalid connection string or cannot connect to database", null);
                }

                // Create dedicated database
                databaseCreated = await _dbProvisioningService.CreateDedicatedDatabaseAsync(tenantId, connectionString);
                if (!databaseCreated)
                {
                    return (false, "Failed to create dedicated database", null);
                }
            }

            // Create tenant with normalized domain
            var tenant = new Tenant
            {
                TenantId = tenantId,
                Name = name,
                Domain = normalizedDomain,
                LogoUrl = logoUrl,
                PrimaryColor = primaryColor,
                DatabaseMode = databaseMode,
                ConnectionString = databaseMode == "Dedicated" ? connectionString : null,
                DatabaseCreated = databaseCreated,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CreatedBy = createdBy,
                LastModified = DateTime.UtcNow,
                ModifiedBy = createdBy
            };

            _context.Tenants.Add(tenant);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Tenant {TenantId} created successfully by {CreatedBy}", tenantId, createdBy);

            // Create IdentityServer client for this tenant (use normalized domain)
            await CreateTenantClientAsync(tenantId, name, normalizedDomain);

            return (true, null, tenant);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating tenant {TenantId}", tenantId);
            return (false, $"Error creating tenant: {ex.Message}", null);
        }
    }

    private async Task CreateTenantClientAsync(string tenantId, string name, string domain)
    {
        try
        {
            var clientId = $"{tenantId}-bff-client";

            // Check if client already exists
            var existingClient = await _configContext.Clients
                .FirstOrDefaultAsync(c => c.ClientId == clientId);

            if (existingClient != null)
            {
                _logger.LogWarning("Client {ClientId} already exists, skipping creation", clientId);
                return;
            }

            var client = new Client
            {
                ClientId = clientId,
                ClientName = $"{name} BFF Client",
                Enabled = true,
                RequireClientSecret = true,
                RequirePkce = true,
                AllowOfflineAccess = true,
                RefreshTokenUsage = (int)Duende.IdentityServer.Models.TokenUsage.ReUse,
                RefreshTokenExpiration = (int)Duende.IdentityServer.Models.TokenExpiration.Sliding,
                SlidingRefreshTokenLifetime = 1296000,
                AccessTokenLifetime = 3600,
                IdentityTokenLifetime = 300,
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow,
                AllowAccessTokensViaBrowser = false,
                FrontChannelLogoutSessionRequired = true
            };

            _configContext.Clients.Add(client);
            await _configContext.SaveChangesAsync();

            var clientDbId = client.Id;

            // ✅ Use Set<T>() method to access DbSets
            // Add client secret
            var clientSecret = new ClientSecret
            {
                ClientId = clientDbId,
                Value = "K7gNU3sdo+OL0wNhqoVWhr3g6s1xYv72ol/pe/Unols=",
                Type = "SharedSecret",
                Created = DateTime.UtcNow
            };
            _configContext.Set<ClientSecret>().Add(clientSecret);

            // Add grant type
            _configContext.Set<ClientGrantType>().Add(new ClientGrantType
            {
                ClientId = clientDbId,
                GrantType = "authorization_code"
            });

            // Add redirect URIs
            _configContext.Set<ClientRedirectUri>().Add(new ClientRedirectUri
            {
                ClientId = clientDbId,
                RedirectUri = $"https://{domain}:5001/signin-oidc"
            });

            // Add post-logout redirect URIs
            _configContext.Set<ClientPostLogoutRedirectUri>().AddRange(new[]
            {
                new ClientPostLogoutRedirectUri
                {
                    ClientId = clientDbId,
                    PostLogoutRedirectUri = $"https://{domain}:5001/logout-complete"
                },
                new ClientPostLogoutRedirectUri
                {
                    ClientId = clientDbId,
                    PostLogoutRedirectUri = $"https://{domain}:5001/signout-callback-oidc"
                }
            });

            // Add scopes
            var scopes = new[] { "openid", "profile", "email", "phone", "custom.profile", "roles", "api1", "offline_access" };
            foreach (var scope in scopes)
            {
                _configContext.Set<ClientScope>().Add(new ClientScope
                {
                    ClientId = clientDbId,
                    Scope = scope
                });
            }

            // Add CORS origin
            _configContext.Set<ClientCorsOrigin>().Add(new ClientCorsOrigin
            {
                ClientId = clientDbId,
                Origin = $"https://{domain}:3000"
            });

            await _configContext.SaveChangesAsync();

            _logger.LogInformation("IdentityServer client {ClientId} created successfully", clientId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating IdentityServer client for tenant {TenantId}", tenantId);
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> UpdateTenantAsync(
        string tenantId,
        string name,
        bool isActive,
        string modifiedBy)
    {
        try
        {
            var tenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null)
            {
                return (false, "Tenant not found");
            }

            tenant.Name = name;
            tenant.IsActive = isActive;
            tenant.UpdatedAt = DateTime.UtcNow;
            tenant.LastModified = DateTime.UtcNow;
            tenant.ModifiedBy = modifiedBy;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Tenant {TenantId} updated successfully by {ModifiedBy}", tenantId, modifiedBy);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating tenant {TenantId}", tenantId);
            return (false, $"Error updating tenant: {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> DeleteTenantAsync(string tenantId)
    {
        try
        {
            var tenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null)
            {
                return (false, "Tenant not found");
            }

            // ✅ FIXED: Check user count in correct database
            var userCount = await GetTenantUserCountAsync(tenantId);
            if (userCount > 0)
            {
                return (false, $"Cannot delete tenant with {userCount} users. Delete users first.");
            }

            // Delete tenant
            _context.Tenants.Remove(tenant);
            await _context.SaveChangesAsync();

            // Delete IdentityServer client
            var clientId = $"{tenantId}-bff-client";
            var client = await _configContext.Clients
                .FirstOrDefaultAsync(c => c.ClientId == clientId);
            if (client != null)
            {
                _configContext.Clients.Remove(client);
                await _configContext.SaveChangesAsync();
            }

            _logger.LogInformation("Tenant {TenantId} deleted successfully", tenantId);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting tenant {TenantId}", tenantId);
            return (false, $"Error deleting tenant: {ex.Message}");
        }
    }

    public async Task<List<Tenant>> GetAllTenantsAsync()
    {
        return await _context.Tenants.OrderBy(t => t.TenantId).ToListAsync();
    }

    public async Task<Tenant?> GetTenantByIdAsync(string tenantId)
    {
        return await _context.Tenants
            .FirstOrDefaultAsync(t => t.TenantId == tenantId);
    }

    // ✅ FIXED: Query correct database based on tenant configuration
    public async Task<int> GetTenantUserCountAsync(string tenantId)
    {
        try
        {
            // 1. Get tenant configuration from shared database
            var tenant = await _context.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);

            if (tenant == null)
            {
                _logger.LogWarning("Tenant {TenantId} not found for user count", tenantId);
                return 0;
            }

            // 2. Determine which database to query
            string connectionString;
            if (tenant.DatabaseMode == "Dedicated" && !string.IsNullOrEmpty(tenant.ConnectionString))
            {
                connectionString = tenant.ConnectionString;
                _logger.LogInformation("Counting users in DEDICATED database for tenant {TenantId}", tenantId);
            }
            else
            {
                connectionString = _configuration.GetConnectionString("DefaultConnection")!;
                _logger.LogInformation("Counting users in SHARED database for tenant {TenantId}", tenantId);
            }

            // 3. Create DbContext with correct connection
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            using var tenantDbContext = new ApplicationDbContext(optionsBuilder.Options);

            // 4. Count users from correct database
            var count = await tenantDbContext.Users
                .CountAsync(u => u.TenantId == tenantId);

            _logger.LogInformation("Found {Count} users for tenant {TenantId} in {DatabaseMode} database",
                count, tenantId, tenant.DatabaseMode);

            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting users for tenant {TenantId}", tenantId);
            return 0;
        }
    }
}