using Crm.Api.Data;
using Crm.Api.Models;

namespace Crm.Tests.Integration;

[Collection("Sql")]
public class CrmRepositoryTests
{
    private readonly ClientRepository _clients;
    private readonly OpportunityRepository _opportunities;

    public CrmRepositoryTests(SqlTestFixture fixture)
    {
        fixture.ResetCrm();
        var db = new Db(SqlTestFixture.ConfigFor(SqlTestFixture.CrmDb));
        _clients = new ClientRepository(db);
        _opportunities = new OpportunityRepository(db);
    }

    [Fact]
    public async Task AddClient_ThenSearchByPartialName_FindsIt()
    {
        await _clients.AddAsync(new Client { Name = "Acme Corp", City = "Tunis" });
        await _clients.AddAsync(new Client { Name = "Globex", City = "Sfax" });

        var results = (await _clients.SearchAsync("acme")).ToList();

        Assert.Single(results);
        Assert.Equal("Acme Corp", results[0].Name);
    }

    [Fact]
    public async Task SearchAsync_EscapesSqlLikeWildcards()
    {
        await _clients.AddAsync(new Client { Name = "100%_Match" });
        await _clients.AddAsync(new Client { Name = "Unrelated" });

        var results = (await _clients.SearchAsync("100%_Match")).ToList();

        Assert.Single(results);
        Assert.Equal("100%_Match", results[0].Name);
    }

    [Fact]
    public async Task DeleteClient_CascadesToOpportunities()
    {
        var clientId = await _clients.AddAsync(new Client { Name = "Acme Corp" });
        await _opportunities.AddAsync(new Opportunity { ClientId = clientId, OwnerId = 1, Title = "Deal", Amount = 100m, Stage = "Lead" });

        await _clients.DeleteAsync(clientId);

        Assert.Empty(await _opportunities.ForClientAsync(clientId));
    }

    [Fact]
    public async Task TotalsAsync_ReturnsAllStages_ZeroFilled()
    {
        var clientId = await _clients.AddAsync(new Client { Name = "Acme Corp" });
        await _opportunities.AddAsync(new Opportunity { ClientId = clientId, OwnerId = 1, Title = "Deal A", Amount = 1000m, Stage = "Won" });
        await _opportunities.AddAsync(new Opportunity { ClientId = clientId, OwnerId = 1, Title = "Deal B", Amount = 500m, Stage = "Won" });

        var totals = await _opportunities.TotalsAsync();

        Assert.Equal(Opportunity.Stages.Length, totals.Count);
        var won = totals.Single(t => t.Stage == "Won");
        Assert.Equal(2, won.Count);
        Assert.Equal(1500m, won.Total);
        var lead = totals.Single(t => t.Stage == "Lead");
        Assert.Equal(0, lead.Count);
    }

    [Fact]
    public async Task StatsAsync_CountsClientsAndContacts()
    {
        await _clients.AddAsync(new Client { Name = "Acme Corp" });
        await _clients.AddAsync(new Client { Name = "Globex" });

        var stats = await _clients.StatsAsync();

        Assert.Equal(2, stats.Clients);
        Assert.Equal(0, stats.Contacts);
    }
}
