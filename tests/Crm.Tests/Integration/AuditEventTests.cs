using System.Net.Http.Json;
using Dapr.Client;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using CrmEvent = Crm.Api.Models.AuditEvent;
using IdentityEvent = Identity.Api.Models.AuditEvent;

namespace Crm.Tests.Integration;

// Runs the real services against the Test databases and captures the events they publish.
[Collection("Sql")]
public class AuditEventTests(SqlTestFixture sql)
{
    private const string Actor = "actorId=42&actorEmail=alice%40x.com";

    private record Created(int Id);

    [Fact]
    public async Task EveryCrmChange_IsLoggedWithWhoAndWhat()
    {
        sql.ResetCrm();
        var events = new List<CrmEvent>();
        var dapr = new Mock<DaprClient>();
        dapr.Setup(d => d.PublishEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CrmEvent>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, CrmEvent e, CancellationToken _) => events.Add(e)).Returns(Task.CompletedTask);
        await using var factory = new WebApplicationFactory<Crm.Api.Data.ClientRepository>();
        using var http = factory.WithWebHostBuilder(b => b
            .ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Server=localhost,1433;Database={SqlTestFixture.CrmDb};User Id=sa;TrustServerCertificate=True"
            }))
            .ConfigureTestServices(s => s.AddSingleton(dapr.Object))).CreateClient();

        var client = await Post(http, "api/clients", new { Name = "Acme" });
        await http.PutAsJsonAsync($"api/clients/{client}?{Actor}", new { Name = "Acme 2" });
        var contact = await Post(http, "api/contacts", new { ClientId = client, FullName = "Bob" });
        await http.PutAsJsonAsync($"api/contacts/{contact}?{Actor}", new { FullName = "Bobby" });
        await http.DeleteAsync($"api/contacts/{contact}?{Actor}");
        var deal = await Post(http, "api/opportunities", new { ClientId = client, OwnerId = 1, Title = "Deal", Amount = 10, Stage = "Lead" });
        await http.PutAsJsonAsync($"api/opportunities/{deal}?{Actor}", new { OwnerId = 1, Title = "Deal", Amount = 20, Stage = "Lead" });
        await http.PostAsync($"api/opportunities/{deal}/move?stage=Won&{Actor}", null);
        var task = await Post(http, "api/activities", new { ClientId = client, AssignedToId = 1, Type = "Call", Subject = "Ring", DueDate = "2027-01-01" });
        await http.PutAsJsonAsync($"api/activities/{task}?{Actor}", new { AssignedToId = 1, Type = "Call", Subject = "Ring", DueDate = "2027-01-02" });
        await http.PostAsJsonAsync($"api/activities/{task}/comments?{Actor}", new { Body = "Went well" });
        await http.PostAsync($"api/activities/{task}/complete?{Actor}", null);
        var open = await http.GetFromJsonAsync<List<Crm.Api.Models.Activity>>("api/activities");
        var done = await http.GetFromJsonAsync<List<Crm.Api.Models.Activity>>("api/activities?done=true");
        var comments = await http.GetFromJsonAsync<List<Crm.Api.Models.TaskComment>>($"api/activities/{task}/comments");
        await http.DeleteAsync($"api/clients/{client}?{Actor}");

        Assert.Equal(
        [
            "client.created Acme", "client.updated Acme 2",
            "contact.created Bob", "contact.updated Bobby", "contact.deleted Bobby",
            "opportunity.created Deal", "opportunity.updated Deal", "opportunity.moved Deal: Lead to Won",
            "task.created Ring", "task.updated Ring", "task.commented Ring", "task.completed Ring",
            "client.deleted Acme 2",
        ], events.Select(e => $"{e.Action} {e.Details}"));
        Assert.All(events, e => Assert.Equal((42, "alice@x.com"), (e.ActorId, e.ActorEmail)));
        Assert.Empty(open!);
        var finished = Assert.Single(done!);
        Assert.Equal((42, 1), (finished.CompletedById, finished.CommentCount));
        Assert.NotNull(finished.CompletedAt);
        Assert.Equal((42, "Went well"), (comments!.Single().AuthorId, comments!.Single().Body));
    }

    [Fact]
    public async Task UserChanges_AreLoggedWithWhoAndWhat()
    {
        sql.ResetIdentity();
        var events = new List<IdentityEvent>();
        var dapr = new Mock<DaprClient>();
        dapr.Setup(d => d.PublishEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IdentityEvent>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, IdentityEvent e, CancellationToken _) => events.Add(e)).Returns(Task.CompletedTask);
        await using var factory = new WebApplicationFactory<Identity.Api.Data.UserRepository>();
        using var http = factory.WithWebHostBuilder(b => b
            .ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Server=localhost,1433;Database={SqlTestFixture.IdentityDb};User Id=sa;TrustServerCertificate=True"
            }))
            .ConfigureTestServices(s => s.AddSingleton(dapr.Object))).CreateClient();

        var id = await Post(http, "api/users", new { FullName = "Jo", Email = "jo@x.com", Password = "secret-pass", Role = "User", IsActive = true });
        await http.PutAsJsonAsync($"api/users/{id}?{Actor}",
            new { FullName = "Jo", Email = "jo@x.com", Role = "ViceAdmin", IsActive = false, NewPassword = "other-pass" });

        Assert.Equal(
            ["user.created jo@x.com (User)", "user.updated jo@x.com: role User to ViceAdmin, disabled, password changed"],
            events.Select(e => $"{e.Action} {e.Details}"));
        Assert.All(events, e => Assert.Equal((42, "alice@x.com"), (e.ActorId, e.ActorEmail)));
    }

    private static async Task<int> Post(HttpClient http, string path, object body)
    {
        var response = await http.PostAsJsonAsync($"{path}?{Actor}", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Created>())!.Id;
    }
}
