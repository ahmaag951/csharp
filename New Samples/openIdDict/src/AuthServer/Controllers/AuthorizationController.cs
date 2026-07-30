using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthServer.Controllers;

public class AuthorizationController : Controller
{
    // Step 1 – User is redirected here by the client with code_challenge
    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    public async Task<IActionResult> Authorize()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OpenIddict server request not found.");

        // Redirect to login page if the user is not yet authenticated
        var result = await HttpContext.AuthenticateAsync("Cookies");
        if (!result.Succeeded)
        {
            return Challenge(
                authenticationSchemes: "Cookies",
                properties: new AuthenticationProperties
                {
                    RedirectUri = Request.PathBase + Request.Path + QueryString.Create(
                        Request.HasFormContentType
                            ? Request.Form.ToList()
                            : Request.Query.ToList())
                });
        }

        var cookiePrincipal = result.Principal!;

        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        var subject = cookiePrincipal.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? cookiePrincipal.FindFirstValue(ClaimTypes.Name)
                   ?? "unknown";

        identity.AddClaim(Claims.Subject, subject);
        identity.AddClaim(Claims.Name,    cookiePrincipal.FindFirstValue(ClaimTypes.Name)  ?? subject);
        identity.AddClaim(Claims.Email,   cookiePrincipal.FindFirstValue(ClaimTypes.Email) ?? $"{subject}@example.com");

        // Honour the scopes the client requested
        identity.SetScopes(request.GetScopes());
        identity.SetDestinations(GetDestinations);

        // OpenIddict stores code_challenge; PKCE will be verified at the token endpoint
        return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    // Step 2 – Client sends the authorization code + code_verifier here
    [HttpPost("~/connect/token")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OpenIddict server request not found.");

        if (!request.IsAuthorizationCodeGrantType())
            throw new InvalidOperationException("Only the authorization_code grant type is supported.");

        // OpenIddict has already verified code_verifier against the stored code_challenge
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        var identity = new ClaimsIdentity(
            result.Principal!.Claims,
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        identity.SetDestinations(GetDestinations);

        return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    // Step 3 (optional) – Client fetches additional user claims with the access token
    [HttpGet("~/connect/userinfo")]
    public async Task<IActionResult> Userinfo()
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var principal = result.Principal!;

        return Ok(new
        {
            sub   = principal.FindFirstValue(Claims.Subject),
            name  = principal.FindFirstValue(Claims.Name),
            email = principal.FindFirstValue(Claims.Email)
        });
    }

    private static IEnumerable<string> GetDestinations(Claim claim)
    {
        // Name and email appear in both the access token and the id_token
        return claim.Type switch
        {
            Claims.Name or Claims.Email => [Destinations.AccessToken, Destinations.IdentityToken],
            _                           => [Destinations.AccessToken]
        };
    }
}
