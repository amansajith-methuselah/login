using BffServer.Data;
using BffServer.Services;
using Microsoft.EntityFrameworkCore;

namespace BffServer.Middleware;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMiddleware> _logger;

    public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService, BffDbContext dbContext)
    {
        var host = context.Request.Host.Host;
        var domain = host.Split('.')[0];

        _logger.LogInformation("BFF TenantMiddleware processing domain: {Domain}", domain);

        // ✅ SPECIAL CASE: Handle admin portal
        if (domain.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            tenantService.SetCurrentTenant("admin");
            tenantService.SetCurrentDomain("admin.localhost");
            _logger.LogInformation("BFF resolved ADMIN portal");
            await _next(context);
            return;
        }

        // Regular tenant resolution
        var fullDomain = $"{domain}.localhost";

        var tenant = await dbContext.Tenants
            .Where(t => t.Domain == fullDomain && t.IsActive)
            .FirstOrDefaultAsync();

        if (tenant != null)
        {
            tenantService.SetCurrentTenant(tenant.TenantId);
            tenantService.SetCurrentDomain(fullDomain);
            _logger.LogInformation("BFF resolved tenant GUID: {TenantId} for domain: {Domain}",
                tenant.TenantId, fullDomain);
        }
        else
        {
            // ✅ Don't set tenant context if tenant not found - let it be null
            // This will cause GetUser to return appropriate response
            _logger.LogWarning("BFF: No active tenant found for domain: {Domain}", fullDomain);
        }

        await _next(context);
    }
}