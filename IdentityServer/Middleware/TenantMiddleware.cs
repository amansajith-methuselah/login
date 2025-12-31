using IdentityServer.Data;
using IdentityServer.Services;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Middleware;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMiddleware> _logger;

    public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService, ApplicationDbContext dbContext)
    {
        var host = context.Request.Host.Host;
        var parts = host.Split('.');
        var domain = parts[0];

        // ✅ SPECIAL CASE: Handle admin portal
        if (domain.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            tenantService.SetCurrentTenant("admin");
            tenantService.SetCurrentDomain("admin.localhost");

            // ✅ CRITICAL: Set in HttpContext.Items for ApplicationDbContext
            context.Items["TenantId"] = "admin";

            _logger.LogInformation("IdentityServer resolved ADMIN portal");
            await _next(context);
            return;
        }

        // Check exact match first
        var normalizedDomain = $"{domain}.localhost".ToLowerInvariant();
        var tenant = await dbContext.Tenants
            .Where(t => t.Domain.ToLower() == normalizedDomain && t.IsActive)
            .FirstOrDefaultAsync();

        if (tenant == null && parts.Length > 1)
        {
            var fullDomainLike = $"{domain}.%";
            tenant = await dbContext.Tenants
                .Where(t => EF.Functions.Like(t.Domain.ToLower(), fullDomainLike) && t.IsActive)
                .FirstOrDefaultAsync();
        }

        if (tenant != null)
        {
            tenantService.SetCurrentTenant(tenant.TenantId);
            tenantService.SetCurrentDomain(tenant.Domain);

            // ✅ CRITICAL: Set in HttpContext.Items for ApplicationDbContext to use
            context.Items["TenantId"] = tenant.TenantId;

            _logger.LogInformation("Resolved tenant: {TenantId} with domain: {Domain}", tenant.TenantId, tenant.Domain);
        }
        else
        {
            _logger.LogWarning("No tenant found for domain: {Domain}", domain);
        }

        await _next(context);
    }
}