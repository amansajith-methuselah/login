using Duende.IdentityServer.Events;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using IdentityServer.Data;
using IdentityServer.Models.AccountViewModels;
using IdentityServer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IdentityServer.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IIdentityServerInteractionService _interaction;
    private readonly IEventService _events;
    private readonly ILogger<AccountController> _logger;
    private readonly ITenantService _tenantService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IIdentityServerInteractionService interaction,
        IEventService events,
        ILogger<AccountController> logger,
        ITenantService tenantService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _interaction = interaction;
        _events = events;
        _logger = logger;
        _tenantService = tenantService;
    }

    #region Login

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        _logger.LogInformation("Login page accessed with ReturnUrl: {ReturnUrl}", returnUrl);

        if (User?.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(returnUrl))
        {
            var context = await _interaction.GetAuthorizationContextAsync(returnUrl);
            if (context != null)
            {
                _logger.LogInformation("User already authenticated, continuing OAuth flow");
                return Redirect(returnUrl);
            }
        }

        // ✅ NEW: Fetch tenant branding information
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!string.IsNullOrEmpty(tenantId))
        {
            var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
            if (tenant != null)
            {
                ViewBag.TenantName = tenant.Name;
                ViewBag.TenantLogo = tenant.LogoUrl;
                ViewBag.TenantPrimaryColor = tenant.PrimaryColor ?? "#667eea"; // Default purple
            }
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewData["ReturnUrl"] = model.ReturnUrl;

        _logger.LogInformation("Login attempt for user: {Username} with ReturnUrl: {ReturnUrl}",
            model.Username, model.ReturnUrl);

        if (ModelState.IsValid)
        {
            // Get current tenant context
            var currentTenantId = _tenantService.GetCurrentTenantId();

            // ✅ SPECIAL CASE: Allow admin portal login
            if (currentTenantId == "admin")
            {
                // Admin users can log in without tenant validation
                var adminResult = await _signInManager.PasswordSignInAsync(
                    model.Username,
                    model.Password,
                    model.RememberLogin,
                    lockoutOnFailure: true);

                if (adminResult.Succeeded)
                {
                    var adminUser = await _userManager.FindByNameAsync(model.Username);

                    await _events.RaiseAsync(new UserLoginSuccessEvent(
                        adminUser.UserName,
                        adminUser.Id,
                        adminUser.UserName,
                        clientId: null));

                    _logger.LogInformation("Admin user {Username} logged in successfully", model.Username);

                    if (!string.IsNullOrEmpty(model.ReturnUrl))
                    {
                        var context = await _interaction.GetAuthorizationContextAsync(model.ReturnUrl);

                        if (context != null)
                        {
                            _logger.LogInformation("OAuth context found. Client: {ClientId}. Redirecting to: {ReturnUrl}",
                                context.Client?.ClientId, model.ReturnUrl);

                            return Redirect(model.ReturnUrl);
                        }

                        if (Url.IsLocalUrl(model.ReturnUrl))
                        {
                            _logger.LogInformation("Local return URL. Redirecting to: {ReturnUrl}", model.ReturnUrl);
                            return Redirect(model.ReturnUrl);
                        }

                        _logger.LogWarning("Return URL is not valid: {ReturnUrl}", model.ReturnUrl);
                    }

                    _logger.LogInformation("No valid return URL. Redirecting to home page.");
                    return RedirectToAction(nameof(HomeController.Index), "Home");
                }

                if (adminResult.RequiresTwoFactor)
                {
                    return RedirectToAction(nameof(LoginWith2fa), new { model.ReturnUrl, model.RememberLogin });
                }

                if (adminResult.IsLockedOut)
                {
                    _logger.LogWarning("Admin user account locked out.");
                    return RedirectToAction(nameof(Lockout));
                }

                await _events.RaiseAsync(new UserLoginFailureEvent(model.Username, "invalid credentials"));
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Regular tenant validation continues below
            if (string.IsNullOrEmpty(currentTenantId))
            {
                _logger.LogError("Login failed: No tenant context available");
                ModelState.AddModelError(string.Empty, "Unable to determine tenant. Please try again.");
                return View(model);
            }

            _logger.LogInformation("Login attempt for user {Username} on tenant {TenantId}",
                model.Username, currentTenantId);

            // Find user and validate tenant BEFORE password check
            var user = await _userManager.FindByNameAsync(model.Username);

            if (user != null && user.TenantId != currentTenantId)
            {
                // User exists but belongs to different tenant
                _logger.LogWarning("Tenant isolation violation: User {Username} (tenant {UserTenant}) attempted login to tenant {CurrentTenant}",
                    model.Username, user.TenantId, currentTenantId);

                await _events.RaiseAsync(new UserLoginFailureEvent(model.Username, "wrong tenant"));

                // Return generic error to prevent tenant enumeration
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Now perform password sign-in
            var result = await _signInManager.PasswordSignInAsync(
                model.Username,
                model.Password,
                model.RememberLogin,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // User already fetched above, but refresh to ensure latest data
                user = await _userManager.FindByNameAsync(model.Username);

                await _events.RaiseAsync(new UserLoginSuccessEvent(
                    user.UserName,
                    user.Id,
                    user.UserName,
                    clientId: null));

                _logger.LogInformation("User {Username} logged in successfully", model.Username);

                if (!string.IsNullOrEmpty(model.ReturnUrl))
                {
                    var context = await _interaction.GetAuthorizationContextAsync(model.ReturnUrl);

                    if (context != null)
                    {
                        _logger.LogInformation("OAuth context found. Client: {ClientId}. Redirecting to: {ReturnUrl}",
                            context.Client?.ClientId, model.ReturnUrl);

                        return Redirect(model.ReturnUrl);
                    }

                    if (Url.IsLocalUrl(model.ReturnUrl))
                    {
                        _logger.LogInformation("Local return URL. Redirecting to: {ReturnUrl}", model.ReturnUrl);
                        return Redirect(model.ReturnUrl);
                    }

                    _logger.LogWarning("Return URL is not valid: {ReturnUrl}", model.ReturnUrl);
                }

                _logger.LogInformation("No valid return URL. Redirecting to home page.");
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }

            if (result.RequiresTwoFactor)
            {
                return RedirectToAction(nameof(LoginWith2fa), new { model.ReturnUrl, model.RememberLogin });
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                return RedirectToAction(nameof(Lockout));
            }

            await _events.RaiseAsync(new UserLoginFailureEvent(model.Username, "invalid credentials"));
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
        }

        return View(model);
    }

    #endregion

    #region Register

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        _logger.LogInformation("Registration page loaded with ReturnUrl: {ReturnUrl}", returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewData["ReturnUrl"] = model.ReturnUrl;

        _logger.LogInformation("Registration submitted with ReturnUrl: {ReturnUrl}", model.ReturnUrl);

        if (ModelState.IsValid)
        {
            // Get current tenant context
            var tenantId = _tenantService.GetCurrentTenantId();

            if (string.IsNullOrEmpty(tenantId))
            {
                _logger.LogError("Registration failed: No tenant context available");
                ModelState.AddModelError(string.Empty, "Unable to determine tenant. Please try again.");
                return View(model);
            }

            _logger.LogInformation("Registering user {Username} for tenant {TenantId}", model.Username, tenantId);

            var user = new ApplicationUser
            {
                UserName = model.Username,
                Email = model.Email,
                EmailConfirmed = true,
                TenantId = tenantId  // CRITICAL: Assign tenant during registration
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                _logger.LogInformation("User created a new account with password.");

                var claims = new List<Claim>
                {
                    new Claim("name", $"{model.FirstName} {model.LastName}"),
                    new Claim("given_name", model.FirstName),
                    new Claim("family_name", model.LastName),
                    new Claim("email", model.Email),
                    new Claim("preferred_username", model.Username),
                    new Claim("email_verified", "true")
                };

                if (!string.IsNullOrEmpty(model.PhoneNumber))
                {
                    claims.Add(new Claim("phone_number", model.PhoneNumber));
                    claims.Add(new Claim("phone_number_verified", "true"));
                    user.PhoneNumber = model.PhoneNumber;
                    user.PhoneNumberConfirmed = true;
                }

                if (model.DateOfBirth.HasValue)
                {
                    claims.Add(new Claim("birthdate", model.DateOfBirth.Value.ToString("yyyy-MM-dd")));
                }

                if (!string.IsNullOrEmpty(model.Country))
                {
                    claims.Add(new Claim("country", model.Country));
                }

                await _userManager.AddClaimsAsync(user, claims);
                await _userManager.UpdateAsync(user);

                _logger.LogInformation("User claims added successfully.");

                await _signInManager.SignInAsync(user, isPersistent: false);

                _logger.LogInformation("User signed in successfully.");

                await _events.RaiseAsync(new UserLoginSuccessEvent(
                    user.UserName,
                    user.Id,
                    user.UserName,
                    clientId: null));

                if (!string.IsNullOrEmpty(model.ReturnUrl))
                {
                    var context = await _interaction.GetAuthorizationContextAsync(model.ReturnUrl);

                    if (context != null)
                    {
                        _logger.LogInformation("OAuth context found. Client: {ClientId}. Redirecting to: {ReturnUrl}",
                            context.Client?.ClientId, model.ReturnUrl);

                        return Redirect(model.ReturnUrl);
                    }
                    else if (Url.IsLocalUrl(model.ReturnUrl))
                    {
                        _logger.LogInformation("Local return URL found. Redirecting to: {ReturnUrl}", model.ReturnUrl);
                        return Redirect(model.ReturnUrl);
                    }
                    else
                    {
                        _logger.LogWarning("Return URL is not local: {ReturnUrl}", model.ReturnUrl);
                    }
                }

                _logger.LogInformation("No OAuth context. Showing success page.");
                return RedirectToAction(nameof(RegisterSuccess), new { returnUrl = model.ReturnUrl });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult RegisterSuccess(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    #endregion

    #region Logout

    [HttpGet]
    public async Task<IActionResult> Logout(string? logoutId)
    {
        _logger.LogInformation("Logout GET initiated with logoutId: {LogoutId}", logoutId);

        // Get context from logout ID - but don't fail if validation fails due to issuer mismatch
        LogoutRequest? context = null;
        try
        {
            context = await _interaction.GetLogoutContextAsync(logoutId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get logout context, but continuing with logout anyway");
        }

        // Perform logout immediately if user is authenticated
        if (User?.Identity?.IsAuthenticated == true)
        {
            var subjectId = User.GetSubjectId();
            var displayName = User.GetDisplayName();

            _logger.LogInformation("User {DisplayName} (ID: {SubjectId}) is authenticated, signing out", displayName, subjectId);

            // Sign out from ASP.NET Core Identity
            await _signInManager.SignOutAsync();

            // Raise logout event
            await _events.RaiseAsync(new UserLogoutSuccessEvent(subjectId, displayName));

            _logger.LogInformation("User {DisplayName} signed out successfully", displayName);
        }
        else
        {
            _logger.LogInformation("User was not authenticated during logout");
        }

        // Try to get post-logout redirect URI from context first
        if (context != null && !string.IsNullOrEmpty(context.PostLogoutRedirectUri))
        {
            _logger.LogInformation("Redirecting to post logout URI from context: {PostLogoutRedirectUri}", context.PostLogoutRedirectUri);
            return Redirect(context.PostLogoutRedirectUri);
        }

        // FALLBACK: Redirect to BFF logout-complete endpoint using tenant domain
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!string.IsNullOrEmpty(tenantId))
        {
            // ✅ SPECIAL CASE: Handle admin logout
            if (tenantId == "admin")
            {
                var adminFallbackUri = "https://admin.localhost:5001/logout-complete";
                _logger.LogWarning("No post logout redirect URI in context, using admin fallback: {FallbackUri}", adminFallbackUri);
                return Redirect(adminFallbackUri);
            }

            // ✅ Regular tenant: Get domain from database
            var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
            if (tenant != null && !string.IsNullOrEmpty(tenant.Domain))
            {
                var fallbackUri = $"https://{tenant.Domain}:5001/logout-complete";
                _logger.LogWarning("No post logout redirect URI in context, using BFF fallback: {FallbackUri}", fallbackUri);
                return Redirect(fallbackUri);
            }
            else
            {
                _logger.LogError("Tenant found but domain is missing for TenantId: {TenantId}", tenantId);
            }
        }

        // Last resort: redirect to root IdentityServer page
        _logger.LogWarning("No post logout redirect URI and no tenant context, redirecting to IdentityServer root");
        return Redirect("~/");
    }

    #endregion

    #region Helpers

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Lockout()
    {
        return View();
    }

    [HttpGet]
    public IActionResult LoginWith2fa(string returnUrl, bool rememberMe)
    {
        return View();
    }

    #endregion
}