using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ─── OAuth2 Configuration ──────────────────────────────────────────────────
var jwtKey   = "super-secret-signing-key-32-chars!!";
var issuer   = "http://localhost:5001";
var audience = "my-api";

// Registered clients (in production, store securely — DB, vault, etc.)
var clients = new Dictionary<string, string>
{
    ["client-app"] = "client-secret-123"
};

// ─── JWT Bearer Authentication ─────────────────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = issuer,
            ValidAudience            = audience,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// ─── POST /token  (OAuth2 Client Credentials flow) ─────────────────────────
// Client sends: grant_type=client_credentials&client_id=...&client_secret=...
app.MapPost("/token", (HttpContext ctx) =>
{
    var form = ctx.Request.Form;

    var grantType    = form["grant_type"].ToString();
    var clientId     = form["client_id"].ToString();
    var clientSecret = form["client_secret"].ToString();

    // Validate grant type
    if (grantType != "client_credentials")
        return Results.BadRequest(new { error = "unsupported_grant_type" });

    // Validate client credentials
    if (!clients.TryGetValue(clientId, out var storedSecret) || storedSecret != clientSecret)
        return Results.Unauthorized();

    // Build JWT access token
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, clientId),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim("scope", "api.read")
    };

    var key         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer:             issuer,
        audience:           audience,
        claims:             claims,
        expires:            DateTime.UtcNow.AddMinutes(30),
        signingCredentials: credentials
    );

    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

    // Standard OAuth2 token response
    return Results.Ok(new
    {
        access_token = tokenString,
        token_type   = "Bearer",
        expires_in   = 1800,
        scope        = "api.read"
    });
});

// ─── GET /api/data  (Protected Resource) ───────────────────────────────────
app.MapGet("/api/data", (ClaimsPrincipal user) =>
{
    // The JwtBearer middleware maps "sub" → ClaimTypes.NameIdentifier automatically
    var clientId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var scope    = user.FindFirstValue("scope");

    return Results.Ok(new
    {
        message  = "Access granted to protected resource!",
        clientId = clientId,
        scope    = scope,
        data     = new[] { "Item A", "Item B", "Item C" }
    });
}).RequireAuthorization();

Console.WriteLine("\n=== OAuth2 Auth Server running ===");
Console.WriteLine("  Token endpoint  : POST http://localhost:5001/token");
Console.WriteLine("  Protected API   : GET  http://localhost:5001/api/data");
Console.WriteLine("==================================\n");

app.Run("http://localhost:5001");

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
