using Duende.IdentityServer.Models;

namespace IdentityServer;

public static class Config
{
    public static IEnumerable<IdentityResource> IdentityResources =>
    new IdentityResource[]
    {
        new IdentityResources.OpenId(),
        new IdentityResources.Profile(),
        new IdentityResources.Email(),
        new IdentityResources.Phone(),
        
        // ✅ ADD THIS - Roles identity resource
        new IdentityResource(
            name: "roles",
            userClaims: new[] { "role" },
            displayName: "User Roles"),
        
        // Custom identity resource for additional claims
        new IdentityResource(
            name: "custom.profile",
            userClaims: new[] { "country", "birthdate", "tenant_id" },  // ✅ Added tenant_id
            displayName: "Custom Profile Information")
    };

    public static IEnumerable<ApiScope> ApiScopes =>
        new ApiScope[]
        {
            new ApiScope("api1", "My API")
        };

    public static IEnumerable<Client> Clients =>
        new Client[]
        {
            // Interactive client (old ClientApp)
            new Client
            {
                ClientId = "interactive",
                ClientSecrets = { new Secret("secret".Sha256()) },

                AllowedGrantTypes = GrantTypes.Code,

                RedirectUris = { "https://localhost:5003/signin-oidc" },
                PostLogoutRedirectUris = { "https://localhost:5003/signout-callback-oidc" },

                AllowedScopes = { "openid", "profile", "api1" },

                RequirePkce = true,
                AllowPlainTextPkce = false
            },
            // BFF client
// BFF client
// BFF client
new Client
{
    ClientId = "bff-client",
    ClientName = "BFF Client",
    ClientSecrets = { new Secret("secret".Sha256()) },
    AllowedGrantTypes = GrantTypes.Code,
    RedirectUris = { "https://localhost:5001/signin-oidc" },
    FrontChannelLogoutUri = "https://localhost:5001/signout-oidc",
    PostLogoutRedirectUris = {
        "https://localhost:5001/signout-callback-oidc",
        "https://localhost:3000"
    },
    AllowedScopes = {
        "openid",
        "profile",
        "email",
        "phone",
        "custom.profile",
        "roles",  // ✅ ADD THIS
        "api1"
    },
    AllowOfflineAccess = true,
    RequirePkce = true,
    AllowPlainTextPkce = false,
    
    // Skip consent screen for first-party client
    RequireConsent = false,
    AllowRememberConsent = false,
    
    // Token lifetimes
    AccessTokenLifetime = 3600, // 1 hour
    IdentityTokenLifetime = 300, // 5 minutes
    
    // Refresh token configuration
    AbsoluteRefreshTokenLifetime = 2592000, // 30 days
    SlidingRefreshTokenLifetime = 1296000, // 15 days
    RefreshTokenUsage = TokenUsage.ReUse,
    RefreshTokenExpiration = TokenExpiration.Sliding,
    UpdateAccessTokenClaimsOnRefresh = true
}
        };
}