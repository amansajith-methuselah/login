using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Data;

public class ApplicationRole : IdentityRole
{
    public string? TenantId { get; set; }
}