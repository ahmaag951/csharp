var builder = WebApplication.CreateBuilder(args);

var authority = $"{builder.Configuration["Keycloak:BaseUrl"]}/realms/{builder.Configuration["Keycloak:Realm"]}";

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = builder.Configuration["Keycloak:ClientId"];
        options.RequireHttpsMetadata = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/hello", (HttpContext ctx) =>
{
    var username = ctx.User.FindFirst("preferred_username")?.Value ?? "Unknown";
    return Results.Ok(new { message = $"Hello, {username}!" });
}).RequireAuthorization();

app.Run();
