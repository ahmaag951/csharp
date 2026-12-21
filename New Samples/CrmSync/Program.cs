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

// Receives Dataverse webhook posts (Account Create/Update) and logs the changed customer.
app.MapPost("/webhook/crm", async (HttpRequest request, ILogger<Program> log) =>
{
    using var doc = await JsonDocument.ParseAsync(request.Body);
    var root = doc.RootElement;

    var message = root.GetProperty("MessageName").GetString();
    var accountId = root.GetProperty("PrimaryEntityId").GetString();

    // Create sends the new values in InputParameters; Update sends the changed fields and the post-update image.
    var name = FindAttribute(root, "name");
    var phone = FindAttribute(root, "telephone1");

    log.LogInformation("CRM {Message}: account {Id} name='{Name}' phone='{Phone}'", message, accountId, name, phone);
    return Results.Ok();
});

// One-time setup: registers a Dataverse webhook that posts Account Create/Update events to the public URL.
app.MapPost("/admin/register-webhook", (WebhookSetupDto setup, ServiceClient crm) =>
{
    // Remove any previous registration so this route can be re-run safely.
    var existing = crm.RetrieveMultiple(new QueryExpression("serviceendpoint")
    {
        ColumnSet = new ColumnSet(false),
        Criteria = { Conditions = { new ConditionExpression("name", ConditionOperator.Equal, "CrmSync Account webhook") } }
    }).Entities;
    foreach (var old in existing)
    {
        foreach (var step in crm.RetrieveMultiple(new QueryExpression("sdkmessageprocessingstep")
        {
            ColumnSet = new ColumnSet(false),
            Criteria = { Conditions = { new ConditionExpression("eventhandler", ConditionOperator.Equal, old.Id) } }
        }).Entities)
        {
            crm.Delete("sdkmessageprocessingstep", step.Id);
        }
        crm.Delete("serviceendpoint", old.Id);
    }

    var endpointId = crm.Create(new Entity("serviceendpoint")
    {
        ["name"] = "CrmSync Account webhook",
        ["contract"] = new OptionSetValue(8),        // Webhook
        ["authtype"] = new OptionSetValue(4),        // Webhook Key (Dataverse requires a key value to post)
        ["authvalue"] = Guid.NewGuid().ToString("N"),
        ["messageformat"] = new OptionSetValue(2),   // JSON
        ["url"] = setup.PublicUrl
    });

    var steps = new List<Guid>();
    foreach (var messageName in new[] { "Create", "Update" })
    {
        var message = crm.RetrieveMultiple(new QueryExpression("sdkmessage")
        {
            ColumnSet = new ColumnSet("sdkmessageid"),
            Criteria = { Conditions = { new ConditionExpression("name", ConditionOperator.Equal, messageName) } }
        }).Entities.First();

        var filter = crm.RetrieveMultiple(new QueryExpression("sdkmessagefilter")
        {
            ColumnSet = new ColumnSet("sdkmessagefilterid"),
            Criteria =
            {
                Conditions =
                {
                    new ConditionExpression("sdkmessageid", ConditionOperator.Equal, message.Id),
                    new ConditionExpression("primaryobjecttypecode", ConditionOperator.Equal, "account")
                }
            }
        }).Entities.First();

        steps.Add(crm.Create(new Entity("sdkmessageprocessingstep")
        {
            ["name"] = $"CrmSync Account {messageName}",
            ["sdkmessageid"] = new EntityReference("sdkmessage", message.Id),
            ["sdkmessagefilterid"] = new EntityReference("sdkmessagefilter", filter.Id),
            ["eventhandler"] = new EntityReference("serviceendpoint", endpointId),
            ["stage"] = new OptionSetValue(40),          // Post-operation
            ["mode"] = new OptionSetValue(1),            // Asynchronous
            ["rank"] = 1,
            ["supporteddeployment"] = new OptionSetValue(0) // Server
        }));
    }

    return Results.Ok(new { endpointId, steps });
});

app.Run();

// Looks up a string attribute in the webhook's target entity (InputParameters) or its post-update image.
static string? FindAttribute(JsonElement root, string attributeName)
{
    foreach (var section in new[] { "InputParameters", "PostEntityImages" })
    {
        if (!root.TryGetProperty(section, out var items)) continue;
        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("value", out var entity) || entity.ValueKind != JsonValueKind.Object) continue;
            if (!entity.TryGetProperty("Attributes", out var attributes)) continue;
            foreach (var attr in attributes.EnumerateArray())
            {
                if (attr.GetProperty("key").GetString() == attributeName &&
                    attr.GetProperty("value").ValueKind == JsonValueKind.String)
                    return attr.GetProperty("value").GetString();
            }
        }
    }
    return null;
}

public record CustomerDto(string Name, string? Phone);
public record WebhookSetupDto(string PublicUrl);
