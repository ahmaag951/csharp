// Authorization Code Flow Demo — Web Client (http://localhost:5001)
//
// Flow:
//   1.  User visits /protected → not authenticated → redirected to /auth/login
//   2.  /auth/login generates a random state, stores it in a cookie, and
//       redirects the browser to AuthServer GET /authorize
//   3.  AuthServer shows login page; user enters credentials
//   4.  AuthServer redirects back: /callback?code=…&state=…
//   5.  /callback validates state (CSRF check), exchanges code for access token
//       via POST /token, then fetches user profile via GET /userinfo
//   6.  App creates a session cookie and redirects to /protected

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

public class Startup
{
    private const string AuthServerBase = "http://localhost:5000";
    private const string ClientId       = "webclient";
    private const string ClientSecret   = "secret123";
    private const string RedirectUri    = "http://localhost:5001/callback";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath  = "/auth/login";
                o.LogoutPath = "/auth/logout";
            });
        services.AddAuthorization();
    }

    public void Configure(WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();

        // ── Home page ─────────────────────────────────────────────────────────
        app.MapGet("/", () => Results.Content("""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8">
                <title>OAuth2 Client Demo</title>
                <style>
                    body{font-family:Arial,sans-serif;max-width:640px;margin:80px auto;padding:0 1rem;color:#333;}
                    h1{font-size:1.6rem;}
                    .btn{display:inline-block;padding:.55rem 1.3rem;background:#4285f4;color:#fff;border-radius:4px;text-decoration:none;font-size:.95rem;}
                    .btn:hover{background:#2b6cd4;}
                    pre{background:#f5f5f5;padding:1rem;border-radius:6px;font-size:.82rem;line-height:1.6;}
                </style>
            </head>
            <body>
            <h1>OAuth2 Authorization Code Flow</h1>
            <p>This app demonstrates the full OAuth2 Authorization Code Flow using a custom Auth Server.</p>
            <pre>
            User → /protected (client)
                 → redirect to AuthServer /authorize
                 → user logs in
                 → AuthServer redirects back with ?code=…
                 → client POSTs code to /token → gets access_token
                 → client calls /userinfo → gets user profile
                 → session cookie set → /protected loads
            </pre>
            <a class="btn" href="/protected">Access Protected Resource</a>
            </body>
            </html>
            """, "text/html"));

        // ── Step 1: initiate the auth code flow ───────────────────────────────
        // Generates a CSRF-prevention state value, stores it in a short-lived
        // cookie, then redirects the browser to the Auth Server's /authorize.
        app.MapGet("/auth/login", (HttpContext ctx) =>
        {
            var state = Guid.NewGuid().ToString("N");
            ctx.Response.Cookies.Append("oauth_state", state,
                new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromMinutes(10) });

            var authorizeUrl =
                $"{AuthServerBase}/authorize" +
                $"?response_type=code" +
                $"&client_id={Uri.EscapeDataString(ClientId)}" +
                $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}" +
                $"&scope={Uri.EscapeDataString("openid profile email")}" +
                $"&state={Uri.EscapeDataString(state)}";

            return Results.Redirect(authorizeUrl);
        });

        // ── Step 2: handle callback from Auth Server ──────────────────────────
        // Validates state (CSRF check), exchanges the auth code for an access
        // token, fetches user profile, and signs the user in via a session cookie.
        app.MapGet("/callback", async (HttpContext ctx, IHttpClientFactory factory) =>
        {
            var code  = ctx.Request.Query["code"].ToString();
            var state = ctx.Request.Query["state"].ToString();
            var error = ctx.Request.Query["error"].ToString();

            if (!string.IsNullOrEmpty(error))
                return Results.Content($"<h2>Authorization error: {System.Net.WebUtility.HtmlEncode(error)}</h2>", "text/html");

            var savedState = ctx.Request.Cookies["oauth_state"];
            if (string.IsNullOrEmpty(savedState) || state != savedState)
                return Results.BadRequest("State mismatch — possible CSRF attack.");

            ctx.Response.Cookies.Delete("oauth_state");

            var http = factory.CreateClient();

            // Token exchange: POST /token
            var tokenResponse = await http.PostAsync($"{AuthServerBase}/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"]    = "authorization_code",
                    ["code"]          = code,
                    ["redirect_uri"]  = RedirectUri,
                    ["client_id"]     = ClientId,
                    ["client_secret"] = ClientSecret
                }));

            if (!tokenResponse.IsSuccessStatusCode)
            {
                var body = await tokenResponse.Content.ReadAsStringAsync();
                return Results.Content($"<h2>Token exchange failed</h2><pre>{body}</pre>", "text/html");
            }

            using var tokenDoc  = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
            var accessToken = tokenDoc.RootElement.GetProperty("access_token").GetString()!;

            // Fetch user profile: GET /userinfo
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var userInfoResponse = await http.GetAsync($"{AuthServerBase}/userinfo");
            using var userInfoDoc = JsonDocument.Parse(await userInfoResponse.Content.ReadAsStringAsync());

            var name  = userInfoDoc.RootElement.GetProperty("name").GetString()!;
            var email = userInfoDoc.RootElement.GetProperty("email").GetString()!;
            var sub   = userInfoDoc.RootElement.GetProperty("sub").GetString()!;

            // Create session cookie
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sub),
                new Claim(ClaimTypes.Name,  name),
                new Claim(ClaimTypes.Email, email),
                new Claim("access_token",   accessToken)
            };

            await ctx.SignInAsync(
                new ClaimsPrincipal(
                    new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

            return Results.Redirect("/protected");
        });

        // ── Protected resource ────────────────────────────────────────────────
        // RequireAuthorization() triggers the cookie challenge, which redirects
        // unauthenticated requests to /auth/login automatically.
        app.MapGet("/protected", (HttpContext ctx) =>
        {
            var name  = ctx.User.FindFirstValue(ClaimTypes.Name);
            var email = ctx.User.FindFirstValue(ClaimTypes.Email);
            var sub   = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var token = ctx.User.FindFirstValue("access_token");

            return Results.Content($$"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="UTF-8">
                    <title>Protected Resource</title>
                    <style>
                        body{font-family:Arial,sans-serif;max-width:640px;margin:80px auto;padding:0 1rem;color:#333;}
                        h1{font-size:1.5rem;}
                        .card{border:1px solid #ddd;border-radius:6px;padding:1.4rem;margin-bottom:1rem;}
                        .label{font-size:.75rem;text-transform:uppercase;letter-spacing:.06em;color:#999;margin-bottom:.2rem;}
                        .token{font-size:.75rem;word-break:break-all;background:#f5f5f5;padding:.5rem;border-radius:4px;}
                        a{color:#4285f4;}
                    </style>
                </head>
                <body>
                <h1>Protected Resource ✓</h1>
                <div class="card">
                    <p class="label">User Profile (from /userinfo)</p>
                    <p><strong>Name:</strong> {{name}}</p>
                    <p><strong>Email:</strong> {{email}}</p>
                    <p><strong>Subject:</strong> {{sub}}</p>
                </div>
                <div class="card">
                    <p class="label">Access Token (from /token exchange)</p>
                    <p class="token">{{token}}</p>
                </div>
                <p><a href="/auth/logout">Log out</a> &nbsp;|&nbsp; <a href="/">Home</a></p>
                </body>
                </html>
                """, "text/html");
        }).RequireAuthorization();

        // ── Logout ────────────────────────────────────────────────────────────
        app.MapGet("/auth/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync();
            return Results.Redirect("/");
        });
    }
}
