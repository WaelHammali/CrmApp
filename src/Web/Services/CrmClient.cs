using CrmApp.Models;
using Dapr.Client;

namespace CrmApp.Services;

// All calls go through the Dapr sidecar via service invocation (app-id "crm").
// The CRM service enforces, at its sidecar, that only "web" may call it.
public class CrmClient(DaprClient dapr, IHttpContextAccessor http) : ICrmClient
{
    private const string AppId = "crm";

    public record DashboardStats(int Clients, int Contacts);
    public record StageTotal(string Stage, int Count, decimal Total);

    // ---- Clients ----
    public Task<List<Client>> SearchClientsAsync(string? q) =>
        dapr.InvokeMethodAsync<List<Client>>(HttpMethod.Get, AppId, $"api/clients?q={Uri.EscapeDataString(q ?? "")}");

    public async Task<Client?> GetClientAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<Client>(HttpMethod.Get, AppId, $"api/clients/{id}"); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public Task<Client> AddClientAsync(Client m) => dapr.InvokeMethodAsync<Client, Client>(HttpMethod.Post, AppId, http.WithActor("api/clients"), m);
    public Task<Client> UpdateClientAsync(int id, Client m) => dapr.InvokeMethodAsync<Client, Client>(HttpMethod.Put, AppId, http.WithActor($"api/clients/{id}"), m);
    public Task DeleteClientAsync(int id) =>
        dapr.InvokeMethodAsync(HttpMethod.Delete, AppId, http.WithActor($"api/clients/{id}"));
    public Task<DashboardStats> StatsAsync() => dapr.InvokeMethodAsync<DashboardStats>(HttpMethod.Get, AppId, "api/dashboard/stats");

    // ---- Contacts ----
    public Task<List<Contact>> ContactsForClientAsync(int clientId) =>
        dapr.InvokeMethodAsync<List<Contact>>(HttpMethod.Get, AppId, $"api/clients/{clientId}/contacts");

    public async Task<Contact?> GetContactAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<Contact>(HttpMethod.Get, AppId, $"api/contacts/{id}"); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public async Task<Contact?> AddContactAsync(Contact m)
    {
        try { return await dapr.InvokeMethodAsync<Contact, Contact>(HttpMethod.Post, AppId, http.WithActor("api/contacts"), m); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public Task<Contact> UpdateContactAsync(int id, Contact m) => dapr.InvokeMethodAsync<Contact, Contact>(HttpMethod.Put, AppId, http.WithActor($"api/contacts/{id}"), m);
    public Task DeleteContactAsync(int id) =>
        dapr.InvokeMethodAsync(HttpMethod.Delete, AppId, http.WithActor($"api/contacts/{id}"));

    // ---- Opportunities ----
    public Task<List<Opportunity>> GetOpportunitiesAsync() => dapr.InvokeMethodAsync<List<Opportunity>>(HttpMethod.Get, AppId, "api/opportunities");
    public Task<List<StageTotal>> OpportunityTotalsAsync() => dapr.InvokeMethodAsync<List<StageTotal>>(HttpMethod.Get, AppId, "api/opportunities/totals");
    public Task<List<Opportunity>> OpportunitiesForClientAsync(int clientId) =>
        dapr.InvokeMethodAsync<List<Opportunity>>(HttpMethod.Get, AppId, $"api/clients/{clientId}/opportunities");

    public async Task<Opportunity?> GetOpportunityAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<Opportunity>(HttpMethod.Get, AppId, $"api/opportunities/{id}"); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public async Task<Opportunity?> AddOpportunityAsync(Opportunity m)
    {
        try { return await dapr.InvokeMethodAsync<Opportunity, Opportunity>(HttpMethod.Post, AppId, http.WithActor("api/opportunities"), m); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public Task<Opportunity> UpdateOpportunityAsync(int id, Opportunity m) => dapr.InvokeMethodAsync<Opportunity, Opportunity>(HttpMethod.Put, AppId, http.WithActor($"api/opportunities/{id}"), m);
    public Task MoveOpportunityAsync(int id, string stage) => dapr.InvokeMethodAsync(HttpMethod.Post, AppId, http.WithActor($"api/opportunities/{id}/move?stage={Uri.EscapeDataString(stage)}"));

    // ---- Activities (tasks) ----
    public Task<List<Activity>> OpenActivitiesAsync(int? userId) =>
        dapr.InvokeMethodAsync<List<Activity>>(HttpMethod.Get, AppId, userId is null ? "api/activities" : $"api/activities?userId={userId}");

    public Task<List<Activity>> ActivitiesForClientAsync(int clientId) =>
        dapr.InvokeMethodAsync<List<Activity>>(HttpMethod.Get, AppId, $"api/clients/{clientId}/activities");

    public async Task<Activity?> GetActivityAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<Activity>(HttpMethod.Get, AppId, $"api/activities/{id}"); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public async Task<Activity?> AddActivityAsync(Activity m)
    {
        try { return await dapr.InvokeMethodAsync<Activity, Activity>(HttpMethod.Post, AppId, http.WithActor("api/activities"), m); }
        catch (InvocationException ex) when (IsNotFound(ex)) { return null; }
    }

    public Task<Activity> UpdateActivityAsync(int id, Activity m) => dapr.InvokeMethodAsync<Activity, Activity>(HttpMethod.Put, AppId, http.WithActor($"api/activities/{id}"), m);
    public Task CompleteActivityAsync(int id) => dapr.InvokeMethodAsync(HttpMethod.Post, AppId, http.WithActor($"api/activities/{id}/complete"));

    public Task<List<Activity>> DoneActivitiesAsync() =>
        dapr.InvokeMethodAsync<List<Activity>>(HttpMethod.Get, AppId, "api/activities?done=true");

    public Task<List<TaskComment>> CommentsAsync(int activityId) =>
        dapr.InvokeMethodAsync<List<TaskComment>>(HttpMethod.Get, AppId, $"api/activities/{activityId}/comments");

    public Task AddCommentAsync(int activityId, string body) =>
        dapr.InvokeMethodAsync(HttpMethod.Post, AppId, http.WithActor($"api/activities/{activityId}/comments"), new { Body = body });

    private static bool IsNotFound(InvocationException ex) => ex.Response?.StatusCode == System.Net.HttpStatusCode.NotFound;
}
