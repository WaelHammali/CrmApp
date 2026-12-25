using Crm.Api.Data;
using Crm.Api.Models;
using Dapr.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<ClientRepository>();
builder.Services.AddScoped<ContactRepository>();
builder.Services.AddScoped<OpportunityRepository>();
builder.Services.AddScoped<ActivityRepository>();
builder.Services.AddDaprClient();

var app = builder.Build();

async Task PublishAuditAsync(DaprClient dapr, string action, int? actorId, string entity, string? entityId, string? details)
{
    try
    {
        await dapr.PublishEventAsync(AuditTopics.PubSub, AuditTopics.Topic,
            new AuditEvent(action, null, actorId, entity, entityId, true, details, DateTime.UtcNow));
    }
    catch (Exception)
    {
        // Audit delivery must never block or fail the primary operation (fire-and-forget, best-effort).
    }
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "crm" }));

// ---- Clients ----
app.MapGet("/api/clients", async (string? q, ClientRepository clients) => Results.Ok(await clients.SearchAsync(q)));
app.MapGet("/api/clients/{id:int}", async (int id, ClientRepository clients) =>
    await clients.GetAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
app.MapPost("/api/clients", async (Client m, ClientRepository clients) =>
    Results.Ok(await clients.GetAsync(await clients.AddAsync(m))));
app.MapPut("/api/clients/{id:int}", async (int id, Client m, ClientRepository clients) =>
{
    if (await clients.GetAsync(id) is null) return Results.NotFound();
    m.Id = id;
    await clients.UpdateAsync(m);
    return Results.Ok(m);
});
app.MapDelete("/api/clients/{id:int}", async (int id, ClientRepository clients, DaprClient dapr) =>
{
    await clients.DeleteAsync(id);
    await PublishAuditAsync(dapr, "client.deleted", null, "Client", id.ToString(), null);
    return Results.Ok();
});
app.MapGet("/api/dashboard/stats", async (ClientRepository clients) => Results.Ok(await clients.StatsAsync()));

// ---- Contacts ----
app.MapGet("/api/clients/{clientId:int}/contacts", async (int clientId, ContactRepository contacts) =>
    Results.Ok(await contacts.ForClientAsync(clientId)));
app.MapGet("/api/contacts/{id:int}", async (int id, ContactRepository contacts) =>
    await contacts.GetAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
app.MapPost("/api/contacts", async (Contact m, ContactRepository contacts, ClientRepository clients) =>
    await clients.GetAsync(m.ClientId) is null ? Results.NotFound() : Results.Ok(await contacts.GetAsync(await contacts.AddAsync(m))));
app.MapPut("/api/contacts/{id:int}", async (int id, Contact m, ContactRepository contacts) =>
{
    var existing = await contacts.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await contacts.UpdateAsync(m);
    return Results.Ok(m);
});
app.MapDelete("/api/contacts/{id:int}", async (int id, ContactRepository contacts) =>
{
    if (await contacts.GetAsync(id) is null) return Results.NotFound();
    await contacts.DeleteAsync(id);
    return Results.Ok();
});

// ---- Opportunities ----
app.MapGet("/api/opportunities", async (OpportunityRepository deals) => Results.Ok(await deals.GetAllAsync()));
app.MapGet("/api/opportunities/totals", async (OpportunityRepository deals) => Results.Ok(await deals.TotalsAsync()));
app.MapGet("/api/clients/{clientId:int}/opportunities", async (int clientId, OpportunityRepository deals) =>
    Results.Ok(await deals.ForClientAsync(clientId)));
app.MapGet("/api/opportunities/{id:int}", async (int id, OpportunityRepository deals) =>
    await deals.GetAsync(id) is { } o ? Results.Ok(o) : Results.NotFound());
app.MapPost("/api/opportunities", async (Opportunity m, OpportunityRepository deals, ClientRepository clients) =>
    await clients.GetAsync(m.ClientId) is null ? Results.NotFound() : Results.Ok(await deals.GetAsync(await deals.AddAsync(m))));
app.MapPut("/api/opportunities/{id:int}", async (int id, Opportunity m, OpportunityRepository deals) =>
{
    var existing = await deals.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await deals.UpdateAsync(m);
    return Results.Ok(m);
});
app.MapPost("/api/opportunities/{id:int}/move", async (int id, string stage, OpportunityRepository deals) =>
{
    if (!Opportunity.Stages.Contains(stage)) return Results.BadRequest();
    await deals.SetStageAsync(id, stage);
    return Results.Ok();
});

// ---- Activities (tasks) ----
app.MapGet("/api/activities", async (int? userId, ActivityRepository activities) => Results.Ok(await activities.OpenAsync(userId)));
app.MapGet("/api/clients/{clientId:int}/activities", async (int clientId, ActivityRepository activities) =>
    Results.Ok(await activities.ForClientAsync(clientId)));
app.MapGet("/api/activities/{id:int}", async (int id, ActivityRepository activities) =>
    await activities.GetAsync(id) is { } a ? Results.Ok(a) : Results.NotFound());
app.MapPost("/api/activities", async (Activity m, ActivityRepository activities, ClientRepository clients) =>
    await clients.GetAsync(m.ClientId) is null ? Results.NotFound() : Results.Ok(await activities.GetAsync(await activities.AddAsync(m))));
app.MapPut("/api/activities/{id:int}", async (int id, Activity m, ActivityRepository activities) =>
{
    var existing = await activities.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await activities.UpdateAsync(m);
    return Results.Ok(m);
});
app.MapPost("/api/activities/{id:int}/complete", async (int id, ActivityRepository activities) =>
{
    await activities.CompleteAsync(id);
    return Results.Ok();
});

app.Run();
