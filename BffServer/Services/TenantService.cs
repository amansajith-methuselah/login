namespace BffServer.Services;

public interface ITenantService
{
    string? GetCurrentTenantId();
    string? GetCurrentDomain(); // ✅ ADD THIS
    void SetCurrentTenant(string tenantId);
    void SetCurrentDomain(string domain);
    string GetTenantAuthority(string tenantId);
    string GetTenantClientId(string tenantId);
}

public class TenantService : ITenantService
{
    private string? _currentTenantId;
    private string? _currentDomain;

    public void SetCurrentTenant(string tenantId)
    {
        _currentTenantId = tenantId;
    }

    public void SetCurrentDomain(string domain)
    {
        _currentDomain = domain;
    }

    public string? GetCurrentTenantId()
    {
        return _currentTenantId;
    }

    // ✅ ADD THIS METHOD
    public string? GetCurrentDomain()
    {
        return _currentDomain;
    }

    public string GetTenantAuthority(string tenantId)
    {
        // ✅ Handle admin portal - use admin.localhost, not localhost
        if (tenantId == "admin")
            return "https://admin.localhost:7140";

        // ✅ Use stored full domain (already includes .localhost)
        if (string.IsNullOrEmpty(_currentDomain))
            return "https://localhost:7140";

        return $"https://{_currentDomain}:7140";
    }

    public string GetTenantClientId(string tenantId)
    {
        // ✅ Handle admin portal - use base bff-client
        if (tenantId == "admin")
            return "bff-client";

        // Use GUID for regular tenants
        return $"{tenantId}-bff-client";
    }
}