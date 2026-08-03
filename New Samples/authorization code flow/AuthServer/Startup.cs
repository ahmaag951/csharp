// Authorization Code Flow Demo — Auth Server (http://localhost:5000)
//
// Endpoints:
//   GET  /authorize  — show login page to the user
//   POST /authorize  — validate credentials, issue auth code, redirect to client
//   POST /token      — exchange auth code for access token
//   GET  /userinfo   — return profile claims for a valid access token

using Microsoft.AspNetCore.Mvc;

public class Startup
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<AuthServerStore>();
    }

    public void Configure(WebApplication app)
    {
        // ── GET /authorize ────────────────────────────────────────────────────
        // Validates the client request and renders the login form.
        app.MapGet("/authorize", (
            [FromQuery(Name = "response_type")] string  responseType,
            [FromQuery(Name = "client_id")]     string  clientId,
            [FromQuery(Name = "redirect_uri")]  string  redirectUri,
            [FromQuery(Name = "scope")]         string? scope,
            [FromQuery(Name = "state")]         string  state,
            [FromQuery(Name = "error")]         string? error,
            AuthServerStore store) =>
        {
            if (responseType != "code")
                return Results.BadRequest("Only response_type=code is supported.");

            if (!store.Clients.TryGetValue(clientId, out var client))
                return Results.BadRequest($"Unknown client_id: {clientId}");

            if (client.RedirectUri != redirectUri)
                return Results.BadRequest("redirect_uri does not match the registered value.");

            var errorBanner = error is not null
                ? $"<p class='error'>{System.Net.WebUtility.HtmlEncode(error)}</p>"
                : "";

            var html = $$"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="UTF-8">
                    <title>Sign In — Auth Server</title>
                    <style>
                        *{box-sizing:border-box;}
                        body{font-family:Arial,sans-serif;background:#f0f2f5;display:flex;justify-content:center;align-items:center;min-height:100vh;margin:0;}
                        .card{background:#fff;border-radius:8px;box-shadow:0 2px 12px rgba(0,0,0,.12);padding:2rem;width:340px;}
                        h2{margin:0 0 .4rem;color:#222;}
                        .hint{font-size:.82rem;color:#666;margin-bottom:1.2rem;}
                        .error{background:#fde;border:1px solid #f99;border-radius:4px;padding:.5rem .8rem;font-size:.85rem;color:#900;}
                        label{display:block;font-size:.85rem;color:#444;margin-bottom:.25rem;}
                        input[type=text],input[type=password]{width:100%;padding:.5rem .7rem;border:1px solid #ccc;border-radius:4px;font-size:.95rem;margin-bottom:1rem;}
                        button{width:100%;padding:.65rem;background:#4285f4;color:#fff;border:none;border-radius:4px;font-size:1rem;cursor:pointer;}
                        button:hover{background:#2b6cd4;}
                        .note{font-size:.78rem;color:#aaa;text-align:center;margin-top:.8rem;}
                    </style>
                </head>
                <body>
                <div class="card">
                    <h2>Sign In</h2>
                    <p class="hint">Application <strong>{{clientId}}</strong> is requesting access.</p>
                    {{errorBanner}}
                    <form method="post" action="/authorize">
                        <input type="hidden" name="client_id"    value="{{clientId}}"    />
                        <input type="hidden" name="redirect_uri" value="{{redirectUri}}" />
                        <input type="hidden" name="state"        value="{{state}}"       />
                        <input type="hidden" name="scope"        value="{{scope}}"       />
                        <label>Username</label>
                        <input type="text"     name="username" placeholder="alice or bob" autocomplete="username"         required />
                        <label>Password</label>
                        <input type="password" name="password" placeholder="password"    autocomplete="current-password" required />
                        <button type="submit">Sign In</button>
                    </form>
                    <p class="note">Demo users: alice / password &nbsp;|&nbsp; bob / password</p>
                </div>
                </body>
                </html>
                """;

            return Results.Content(html, "text/html");
        });

        // ── POST /authorize ───────────────────────────────────────────────────
        // Validates credentials, generates a short-lived auth code, and
        // redirects the browser back to redirect_uri with ?code=…&state=…
        app.MapPost("/authorize", async (HttpContext ctx, AuthServerStore store) =>
        {
            var form        = await ctx.Request.ReadFormAsync();
            var clientId    = form["client_id"].ToString();
            var redirectUri = form["redirect_uri"].ToString();
            var state       = form["state"].ToString();
            var scope       = form["scope"].ToString();
            var username    = form["username"].ToString().ToLowerInvariant();
            var password    = form["password"].ToString();

            if (!store.Clients.TryGetValue(clientId, out var client) || client.RedirectUri != redirectUri)
                return Results.BadRequest("Invalid client or redirect_uri.");

            if (!store.Users.TryGetValue(username, out var user) || user.Password != password)
            {
                var loginUrl =
                    $"/authorize?response_type=code" +
                    $"&client_id={Uri.EscapeDataString(clientId)}" +
                    $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                    $"&scope={Uri.EscapeDataString(scope)}" +
                    $"&state={Uri.EscapeDataString(state)}" +
                    $"&error={Uri.EscapeDataString("Invalid username or password.")}";
                return Results.Redirect(loginUrl);
            }

            var code = AuthServerStore.GenerateToken();
            // Auth code is single-use and expires in 5 minutes
            store.AuthCodes[code] = new AuthCode(code, clientId, redirectUri, user.Username, DateTime.UtcNow.AddMinutes(5));

            var callbackUrl = $"{redirectUri}?code={Uri.EscapeDataString(code)}&state={Uri.EscapeDataString(state)}";
            return Results.Redirect(callbackUrl);
        });

        // ── POST /token ───────────────────────────────────────────────────────
        // Client exchanges the one-time auth code for an access token.
        // Authenticates the client via client_id + client_secret in the body.
        app.MapPost("/token", async (HttpContext ctx, AuthServerStore store) =>
        {
            var form         = await ctx.Request.ReadFormAsync();
            var grantType    = form["grant_type"].ToString();
            var code         = form["code"].ToString();
            var redirectUri  = form["redirect_uri"].ToString();
            var clientId     = form["client_id"].ToString();
            var clientSecret = form["client_secret"].ToString();

            if (grantType != "authorization_code")
                return Results.Json(new { error = "unsupported_grant_type" }, statusCode: 400);

            if (!store.Clients.TryGetValue(clientId, out var client) || client.Secret != clientSecret)
                return Results.Json(new { error = "invalid_client" }, statusCode: 401);

            // TryRemove makes the code single-use
            if (!store.AuthCodes.TryRemove(code, out var authCode))
                return Results.Json(new { error = "invalid_grant", error_description = "Unknown or already used code." }, statusCode: 400);

            if (authCode.ClientId != clientId || authCode.RedirectUri != redirectUri)
                return Results.Json(new { error = "invalid_grant" }, statusCode: 400);

            if (authCode.ExpiresAt < DateTime.UtcNow)
                return Results.Json(new { error = "invalid_grant", error_description = "Authorization code has expired." }, statusCode: 400);

            var accessToken = AuthServerStore.GenerateToken();
            store.AccessTokens[accessToken] = new TokenInfo(accessToken, authCode.Subject, DateTime.UtcNow.AddHours(1));

            return Results.Json(new
            {
                access_token = accessToken,
                token_type   = "Bearer",
                expires_in   = 3600,
                scope        = "openid profile email"
            });
        });

        // ── GET /userinfo ─────────────────────────────────────────────────────
        // Returns profile claims for the user tied to the supplied Bearer token.
        app.MapGet("/userinfo", (HttpContext ctx, AuthServerStore store) =>
        {
            var authHeader = ctx.Request.Headers.Authorization.ToString();
            if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return Results.Unauthorized();

            var token = authHeader["Bearer ".Length..].Trim();

            if (!store.AccessTokens.TryGetValue(token, out var tokenInfo) || tokenInfo.ExpiresAt < DateTime.UtcNow)
                return Results.Unauthorized();

            if (!store.Users.TryGetValue(tokenInfo.Subject, out var user))
                return Results.Unauthorized();

            return Results.Json(new { sub = user.Username, name = user.FullName, email = user.Email });
        });
    }
}
