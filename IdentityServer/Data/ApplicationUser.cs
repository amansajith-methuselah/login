using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Data;

public class ApplicationUser : IdentityUser
{
    // Tenant identifier for multi-tenancy
    public string? TenantId { get; set; }
}