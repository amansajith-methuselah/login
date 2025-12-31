namespace BffServer.Models;

public class Tenant
{
    public int Id { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    // ✅ ADD THESE PROPERTIES
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public string DatabaseMode { get; set; } = "Shared";
    public string? ConnectionString { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}