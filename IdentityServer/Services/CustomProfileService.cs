using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using IdentityServer.Data;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace IdentityServer.Services;

public class CustomProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CustomProfileService> _logger;

    public CustomProfileService(
        UserManager<ApplicationUser> userManager,
        ILogger<CustomProfileService> logger)
    {
        _userManager = userManager;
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

        // ✅ Get user roles and add them as claims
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