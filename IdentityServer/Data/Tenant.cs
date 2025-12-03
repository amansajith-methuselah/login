namespace IdentityServer.Data;

public class Tenant
{
    public int Id { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string DatabaseMode { get; set; } = "Shared";
    public string? ConnectionString { get; set; }
    public bool DatabaseCreated { get; set; } = false;
    public string? CreatedBy { get; set; }
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
    public string? ModifiedBy { get; set; }
}