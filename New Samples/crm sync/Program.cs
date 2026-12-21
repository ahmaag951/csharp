using System.Text.Json;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

var builder = WebApplication.CreateBuilder(args);

// Signs in as your own user (OAuth with the SDK's built-in app ID), so no Entra app registration or secret is needed.
var connectionString = builder.Configuration["Dataverse:ConnectionString"]
    ?? throw new InvalidOperationException("Set Dataverse:ConnectionString in appsettings.json.");

builder.Services.AddSingleton(_ => new ServiceClient(connectionString));
var app = builder.Build();

// Read Accounts from Dataverse.
app.MapGet("/customers", (ServiceClient crm) =>
{
    var query = new QueryExpression("account")
    {
        ColumnSet = new ColumnSet("name", "telephone1"),
        TopCount = 100
    };
    var results = crm.RetrieveMultiple(query).Entities
        .Select(e => new
        {
            id = e.Id,
            name = e.GetAttributeValue<string>("name"),
            phone = e.GetAttributeValue<string>("telephone1")
        });
    return Results.Ok(results);
});

// Create an Account in Dataverse from .NET.
app.MapPost("/customers", (CustomerDto dto, ServiceClient crm) =>
{
    var account = new Entity("account")
    {
        ["name"] = dto.Name,
        ["telephone1"] = dto.Phone
    };
    var id = crm.Create(account);
    return Results.Created($"/customers/{id}", new { id });
});

// Receives Dataverse webhook (service endpoint) posts when an Account changes.
app.MapPost("/webhook/crm", async (HttpRequest request, ILogger<Program> log) =>
{
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();
    log.LogInformation("Dataverse webhook received: {Body}", body);
    return Results.Ok();
});

app.Run();

public record CustomerDto(string Name, string? Phone);
