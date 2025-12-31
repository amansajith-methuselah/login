using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using IdentityServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IdentityServer.Services;

public class CustomProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CustomProfileService> _logger;

    public CustomProfileService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        IConfiguration configuration,
        ILogger<CustomProfileService> logger)
    {
        _userManager = userManager;
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task GetProfileDataAsync(ProfileDataRequestContext context)
    {
        var user = await _userManager.GetUserAsync(context.Subject);
        if (user == null)
        {
            _logger.LogWarning("User not found for subject: {Subject}", context.Subject.GetSubjectId());
            return;
        }

        var claims = new List<Claim>
        {
            new Claim("sub", user.Id),
            new Claim("name", user.UserName ?? string.Empty),
            new Claim("email", user.Email ?? string.Empty),
            new Claim("tenant_id", user.TenantId ?? string.Empty)
        };

        // ✅ FIXED: Query Tenants table from SHARED database
        if (!string.IsNullOrEmpty(user.TenantId))
        {
            // Create DbContext with SHARED database connection
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(_configuration.GetConnectionString("DefaultConnection"));

            using var sharedDbContext = new ApplicationDbContext(optionsBuilder.Options);

            var tenant = await sharedDbContext.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenantId == user.TenantId);

            if (tenant != null)
            {
                claims.Add(new Claim("tenant_name", tenant.Name));
                _logger.LogInformation("Added tenant_name claim: {TenantName} for user {UserName}",
                    tenant.Name, user.UserName);
            }
            else
            {
                _logger.LogWarning("Tenant {TenantId} not found in shared database for user {UserName}",
                    user.TenantId, user.UserName);
            }
        }

        // Get user roles and add them as claims
        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
            _logger.LogInformation("Added role {Role} for user {UserName}", role, user.UserName);
        }

        // Add claims to issued claims
        context.IssuedClaims.AddRange(claims);
        _logger.LogInformation("Profile data generated for user {UserName} with {ClaimsCount} claims",
            user.UserName, claims.Count);
    }

    public async Task IsActiveAsync(IsActiveContext context)
    {
        var user = await _userManager.GetUserAsync(context.Subject);
        context.IsActive = user != null;
    }
}