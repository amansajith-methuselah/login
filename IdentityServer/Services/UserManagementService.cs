using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using IdentityServer.Data;

namespace IdentityServer.Services;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserManagementService> _logger;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        ILogger<UserManagementService> logger)
    {
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    public async Task<List<ApplicationUser>> GetTenantUsersAsync(string tenantId)
    {
        try
        {
            return await _context.Users
                .Where(u => u.TenantId == tenantId)
                .OrderBy(u => u.UserName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users for tenant {TenantId}", tenantId);
            return new List<ApplicationUser>();
        }
    }

    public async Task<(bool Success, string? Error)> DeleteUserAsync(string userId, string tenantId)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return (false, "User not found");
            }

            // Verify user belongs to the specified tenant
            if (user.TenantId != tenantId)
            {
                return (false, "User does not belong to this tenant");
            }

            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
                _logger.LogInformation("User {UserId} deleted from tenant {TenantId}", userId, tenantId);
                return (true, null);
            }

            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return (false, $"Failed to delete user: {errors}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId} from tenant {TenantId}", userId, tenantId);
            return (false, $"Error deleting user: {ex.Message}");
        }
    }

    public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
    {
        try
        {
            return await _userManager.FindByIdAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user {UserId}", userId);
            return null;
        }
    }
}