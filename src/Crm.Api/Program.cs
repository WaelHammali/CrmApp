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

async Task PublishAuditAsync(DaprClient dapr, string action, Actor actor, string entity, int entityId, string? details)
{
    try
    {
        await dapr.PublishEventAsync(AuditTopics.PubSub, AuditTopics.Topic,
            new AuditEvent(action, actor.ActorEmail, actor.ActorId, entity, entityId.ToString(), true, details, DateTime.UtcNow));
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
app.MapPost("/api/clients", async (Client m, [AsParameters] Actor actor, ClientRepository clients, DaprClient dapr) =>
{
    var id = await clients.AddAsync(m);
    await PublishAuditAsync(dapr, "client.created", actor, "Client", id, m.Name);
    return Results.Ok(await clients.GetAsync(id));
});
app.MapPut("/api/clients/{id:int}", async (int id, Client m, [AsParameters] Actor actor, ClientRepository clients, DaprClient dapr) =>
{
    if (await clients.GetAsync(id) is null) return Results.NotFound();
    m.Id = id;
    await clients.UpdateAsync(m);
    await PublishAuditAsync(dapr, "client.updated", actor, "Client", id, m.Name);
    return Results.Ok(m);
});
app.MapDelete("/api/clients/{id:int}", async (int id, [AsParameters] Actor actor, ClientRepository clients, DaprClient dapr) =>
{
    var client = await clients.GetAsync(id);
    if (client is null) return Results.NotFound();
    await clients.DeleteAsync(id);
    await PublishAuditAsync(dapr, "client.deleted", actor, "Client", id, client.Name);
    return Results.Ok();
});
app.MapGet("/api/dashboard/stats", async (ClientRepository clients) => Results.Ok(await clients.StatsAsync()));

// ---- Contacts ----
app.MapGet("/api/clients/{clientId:int}/contacts", async (int clientId, ContactRepository contacts) =>
    Results.Ok(await contacts.ForClientAsync(clientId)));
app.MapGet("/api/contacts/{id:int}", async (int id, ContactRepository contacts) =>
    await contacts.GetAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
app.MapPost("/api/contacts", async (Contact m, [AsParameters] Actor actor, ContactRepository contacts, ClientRepository clients, DaprClient dapr) =>
{
    if (await clients.GetAsync(m.ClientId) is null) return Results.NotFound();
    var id = await contacts.AddAsync(m);
    await PublishAuditAsync(dapr, "contact.created", actor, "Contact", id, m.FullName);
    return Results.Ok(await contacts.GetAsync(id));
});
app.MapPut("/api/contacts/{id:int}", async (int id, Contact m, [AsParameters] Actor actor, ContactRepository contacts, DaprClient dapr) =>
{
    var existing = await contacts.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await contacts.UpdateAsync(m);
    await PublishAuditAsync(dapr, "contact.updated", actor, "Contact", id, m.FullName);
    return Results.Ok(m);
});
app.MapDelete("/api/contacts/{id:int}", async (int id, [AsParameters] Actor actor, ContactRepository contacts, DaprClient dapr) =>
{
    var contact = await contacts.GetAsync(id);
    if (contact is null) return Results.NotFound();
    await contacts.DeleteAsync(id);
    await PublishAuditAsync(dapr, "contact.deleted", actor, "Contact", id, contact.FullName);
    return Results.Ok();
});

// ---- Opportunities ----
app.MapGet("/api/opportunities", async (OpportunityRepository deals) => Results.Ok(await deals.GetAllAsync()));
app.MapGet("/api/opportunities/totals", async (OpportunityRepository deals) => Results.Ok(await deals.TotalsAsync()));
app.MapGet("/api/clients/{clientId:int}/opportunities", async (int clientId, OpportunityRepository deals) =>
    Results.Ok(await deals.ForClientAsync(clientId)));
app.MapGet("/api/opportunities/{id:int}", async (int id, OpportunityRepository deals) =>
    await deals.GetAsync(id) is { } o ? Results.Ok(o) : Results.NotFound());
app.MapPost("/api/opportunities", async (Opportunity m, [AsParameters] Actor actor, OpportunityRepository deals, ClientRepository clients, DaprClient dapr) =>
{
    if (await clients.GetAsync(m.ClientId) is null) return Results.NotFound();
    var id = await deals.AddAsync(m);
    await PublishAuditAsync(dapr, "opportunity.created", actor, "Opportunity", id, m.Title);
    return Results.Ok(await deals.GetAsync(id));
});
app.MapPut("/api/opportunities/{id:int}", async (int id, Opportunity m, [AsParameters] Actor actor, OpportunityRepository deals, DaprClient dapr) =>
{
    var existing = await deals.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await deals.UpdateAsync(m);
    await PublishAuditAsync(dapr, "opportunity.updated", actor, "Opportunity", id, m.Title);
    return Results.Ok(m);
});
app.MapPost("/api/opportunities/{id:int}/move", async (int id, string stage, [AsParameters] Actor actor, OpportunityRepository deals, DaprClient dapr) =>
{
    if (!Opportunity.Stages.Contains(stage)) return Results.BadRequest();
    var deal = await deals.GetAsync(id);
    await deals.SetStageAsync(id, stage);
    if (deal is not null && deal.Stage != stage)
        await PublishAuditAsync(dapr, "opportunity.moved", actor, "Opportunity", id, $"{deal.Title}: {deal.Stage} to {stage}");
    return Results.Ok();
});

// ---- Activities (tasks) ----
app.MapGet("/api/activities", async (int? userId, bool? done, ActivityRepository activities) =>
    Results.Ok(done == true ? await activities.DoneAsync() : await activities.OpenAsync(userId)));
app.MapGet("/api/clients/{clientId:int}/activities", async (int clientId, ActivityRepository activities) =>
    Results.Ok(await activities.ForClientAsync(clientId)));
app.MapGet("/api/activities/{id:int}", async (int id, ActivityRepository activities) =>
    await activities.GetAsync(id) is { } a ? Results.Ok(a) : Results.NotFound());
app.MapPost("/api/activities", async (Activity m, [AsParameters] Actor actor, ActivityRepository activities, ClientRepository clients, DaprClient dapr) =>
{
    if (await clients.GetAsync(m.ClientId) is null) return Results.NotFound();
    var id = await activities.AddAsync(m);
    await PublishAuditAsync(dapr, "task.created", actor, "Task", id, m.Subject);
    return Results.Ok(await activities.GetAsync(id));
});
app.MapPut("/api/activities/{id:int}", async (int id, Activity m, [AsParameters] Actor actor, ActivityRepository activities, DaprClient dapr) =>
{
    var existing = await activities.GetAsync(id);
    if (existing is null) return Results.NotFound();
    (m.Id, m.ClientId) = (id, existing.ClientId);
    await activities.UpdateAsync(m, actor.ActorId);
    await PublishAuditAsync(dapr, "task.updated", actor, "Task", id, m.Subject);
    return Results.Ok(m);
});
app.MapPost("/api/activities/{id:int}/complete", async (int id, [AsParameters] Actor actor, ActivityRepository activities, DaprClient dapr) =>
{
    var task = await activities.GetAsync(id);
    await activities.CompleteAsync(id, actor.ActorId);
    if (task is not null) await PublishAuditAsync(dapr, "task.completed", actor, "Task", id, task.Subject);
    return Results.Ok();
});
app.MapGet("/api/activities/{id:int}/comments", async (int id, ActivityRepository activities) =>
    Results.Ok(await activities.CommentsAsync(id)));
app.MapPost("/api/activities/{id:int}/comments", async (int id, CommentRequest r, [AsParameters] Actor actor, ActivityRepository activities, DaprClient dapr) =>
{
    var body = r.Body?.Trim();
    if (actor.ActorId is null || string.IsNullOrEmpty(body) || body.Length > 1000) return Results.BadRequest();
    var task = await activities.GetAsync(id);
    if (task is null) return Results.NotFound();
    await activities.AddCommentAsync(id, actor.ActorId.Value, body);
    await PublishAuditAsync(dapr, "task.commented", actor, "Task", id, task.Subject);
    return Results.Ok();
});

app.Run();
