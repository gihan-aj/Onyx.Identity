using Microsoft.AspNetCore.Identity;
using Onyx.Identity.Data;
using OpenIddict.Abstractions;
using System.Globalization;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Onyx.Identity.Services;

public class TestData
{
    private readonly ApplicationDbContext _context;
    private readonly IOpenIddictApplicationManager _applicationManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IOpenIddictScopeManager _scopeManager;

    public TestData(
        ApplicationDbContext context,
        IOpenIddictApplicationManager applicationManager,
        UserManager<IdentityUser> userManager,
        IOpenIddictScopeManager scopeManager)
    {
        _context = context;
        _applicationManager = applicationManager;
        _userManager = userManager;
        _scopeManager = scopeManager;
    }

    public async Task SeedAsync()
    {
        await _context.Database.EnsureCreatedAsync();

        // --- Seed Scopes ---
        if(await _scopeManager.FindByNameAsync(Scopes.Profile) is null)
        {
            await _scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = Scopes.Profile,
                DisplayNames = { { CultureInfo.InvariantCulture, "Profile data" } }
            });
        }
        if(await _scopeManager.FindByNameAsync(Scopes.Email) is null)
        {
            await _scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = Scopes.Email,
                DisplayNames = { { CultureInfo.InvariantCulture, "Email address" } }
            });
        }
        if (await _scopeManager.FindByNameAsync(Scopes.Roles) is null)
        {
            await _scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = Scopes.Roles,
                DisplayNames = { { CultureInfo.InvariantCulture, "User roles" } }
            });
        }

        // --- Seed Client ---
        if (await _applicationManager.FindByClientIdAsync("postman-client") is null)
        {
            await _applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "postman-client",
                ClientSecret = "postman-secret", // A secret is required for the code flow
                DisplayName = "Postman Test Client",
                RedirectUris = { new Uri("https://oauth.pstmn.io/v1/callback") },
                Permissions =
                {
                    Permissions.Endpoints.Authorization,
                    Permissions.Endpoints.Token,
                    Permissions.GrantTypes.AuthorizationCode,
                    Permissions.ResponseTypes.Code,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Scopes.Roles
                }
            });
        }

        // --- Seed User ---
        if(await _userManager.FindByNameAsync("test.user@onyx.com") is null)
        {
            var testUser = new IdentityUser
            {
                UserName = "test.user@onyx.com",
                Email = "test.user@onyx.com",
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(testUser, "Pass@word1");
            if (!result.Succeeded)
            {
                throw new Exception("Could not create test user");
            }
        }
    }
}