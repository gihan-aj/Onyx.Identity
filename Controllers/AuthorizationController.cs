using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Onyx.Identity.Controllers;

public class AuthenticationController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;

    public AuthenticationController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Authorize()
    {
        // 1. Retrieve the OpenIddict request from the context
        var request = HttpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

        // 2. Check if the user is already authenticated
        var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);

        // 3. If the user is not authenticated, challenge them to log in
        if (result == null || !result.Succeeded)
        {
            // This is the crucial part: we redirect to our own login page.
            // The "returnUrl" parameter tells the login page where to send the user back to
            // after they've successfully logged in.
            return Challenge(
                authenticationSchemes: IdentityConstants.ApplicationScheme,
                properties: new AuthenticationProperties
                {
                    RedirectUri = Request.PathBase + Request.Path + QueryString.Create(
                        Request.Query.Select(parameter => new KeyValuePair<string, string?>(parameter.Key, parameter.Value)))
                });
        }

        // 4. If the user is authenticated, create their claims principal
        var user = await _userManager.GetUserAsync(result.Principal) ??
            throw new InvalidOperationException("The user details cannot be retrieved.");

        var claims = new List<Claim>
        {
            new Claim(Claims.Subject, await _userManager.GetUserIdAsync(user)),
            new Claim(Claims.Name, await _userManager.GetUserNameAsync(user)?? "user").SetDestinations(Destinations.AccessToken),
        };
        // Add other claims like email, roles etc. if requested by the client

        var claimsIdentity = new ClaimsIdentity(claims, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

        // This is required to ensure the claims are correctly passed to OpenIddict
        claimsPrincipal.SetScopes(request.GetScopes());

        // 5. Let OpenIddict handle the rest of the flow and generate the authorization code
        return SignIn(claimsPrincipal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}