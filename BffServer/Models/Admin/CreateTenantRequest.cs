namespace BffServer.Models.Admin;

public class CreateTenantRequest
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;  // ✅ Changed from DisplayName
    public string Domain { get; set; } = string.Empty;  // ✅ Changed from DomainName
    public string? LogoUrl { get; set; }  // ✅ Added
    public string? PrimaryColor { get; set; }  // ✅ Added
    public string DatabaseMode { get; set; } = "Shared"; // "Shared" or "Dedicated"
    public string? ConnectionString { get; set; }
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminUsername { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class UpdateTenantRequest
{
    public string Name { get; set; } = string.Empty;  // ✅ Changed from DisplayName
    public string? LogoUrl { get; set; }  // ✅ Added
    public string? PrimaryColor { get; set; }  // ✅ Added
    public bool IsActive { get; set; }
}

public class TenantResponse
{
    public int Id { get; set; }  // ✅ Added primary key
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;  // ✅ Changed from DisplayName
    public string Domain { get; set; } = string.Empty;  // ✅ Changed from DomainName
    public string? LogoUrl { get; set; }  // ✅ Added
    public string? PrimaryColor { get; set; }  // ✅ Added
    public string DatabaseMode { get; set; } = string.Empty;
    public bool DatabaseCreated { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }  // ✅ Added
    public DateTime LastModified { get; set; }
    public string? CreatedBy { get; set; }  // ✅ Added
    public string? ModifiedBy { get; set; }  // ✅ Added
    public int UserCount { get; set; }
}

public class TenantUserResponse
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool IsLockedOut { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public int AccessFailedCount { get; set; }
    public string TenantId { get; set; } = string.Empty;
}

public class DeleteUserRequest
{
    public string UserId { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
}