using IdentityServer.Data;

namespace IdentityServer.Services;

public interface IUserManagementService
{
    Task<List<ApplicationUser>> GetTenantUsersAsync(string tenantId);
    Task<(bool Success, string? Error)> DeleteUserAsync(string userId, string tenantId);
    Task<ApplicationUser?> GetUserByIdAsync(string userId);
}