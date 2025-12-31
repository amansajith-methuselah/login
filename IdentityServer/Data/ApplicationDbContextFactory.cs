using IdentityServer.Services;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Data;

public class ApplicationDbContextFactory
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITenantConnectionResolver _connectionResolver;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApplicationDbContext> _logger;

    public ApplicationDbContextFactory(
        IHttpContextAccessor httpContextAccessor,
        ITenantConnectionResolver connectionResolver,
        IConfiguration configuration,
        ILogger<ApplicationDbContext> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _connectionResolver = connectionResolver;
        _configuration = configuration;
        _logger = logger;
    }

    public ApplicationDbContext CreateDbContext()
    {
        var defaultConnection = _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        string connectionToUse = defaultConnection;
        string databaseName = "duende"; // Default

        // Try to resolve tenant-specific connection
        if (_httpContextAccessor?.HttpContext != null)
        {
            var tenantId = _httpContextAccessor.HttpContext.Items["TenantId"]?.ToString();

            if (!string.IsNullOrEmpty(tenantId))
            {
                try
                {
                    var tenantConnection = _connectionResolver.GetConnectionStringAsync(tenantId).GetAwaiter().GetResult();

                    if (!string.IsNullOrEmpty(tenantConnection))
                    {
                        connectionToUse = tenantConnection;

                        // Extract database name for logging
                        var match = System.Text.RegularExpressions.Regex.Match(tenantConnection, @"Database=([^;]+)");
                        if (match.Success)
                        {
                            databaseName = match.Groups[1].Value;
                        }

                        _logger.LogWarning("🔥🔥🔥 FACTORY: Creating DbContext for tenant {TenantId} using DATABASE: {DatabaseName}", tenantId, databaseName);
                    }
                    else
                    {
                        _logger.LogDebug("FACTORY: No dedicated connection for tenant {TenantId}, using default database", tenantId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ FACTORY: Error resolving connection for tenant {TenantId}, using default", tenantId);
                }
            }
            else
            {
                _logger.LogDebug("FACTORY: No tenantId in HttpContext.Items, using default connection");
            }
        }
        else
        {
            _logger.LogDebug("FACTORY: No HttpContext available, using default connection");
        }

        // Create options with the resolved connection
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(connectionToUse);

        // Create DbContext with properly configured options
        return new ApplicationDbContext(
            optionsBuilder.Options,
            _httpContextAccessor,
            _connectionResolver,
            _configuration,
            _logger);
    }
}