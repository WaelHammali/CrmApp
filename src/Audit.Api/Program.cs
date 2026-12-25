using Audit.Api.Data;
using Audit.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<AuditRepository>();

var app = builder.Build();

app.UseCloudEvents();
app.MapSubscribeHandler();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "audit" }));

app.MapPost("/events/audit", async (AuditEvent e, AuditRepository repo) =>
{
    await repo.AddAsync(e);
    return Results.Ok();
}).WithTopic(AuditTopics.PubSub, AuditTopics.Topic);

app.MapGet("/api/audit", async (string? actorEmail, string? action, DateTime? from, DateTime? to, bool? success, AuditRepository repo) =>
    Results.Ok(await repo.SearchAsync(actorEmail, action, from, to, success)));

app.Run();
