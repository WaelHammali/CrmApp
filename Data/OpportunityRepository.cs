using CrmApp.Models;
using Dapper;

namespace CrmApp.Data;

public class OpportunityRepository(Db db)
{
    private const string Select = @"SELECT o.*, c.Name AS ClientName, u.FullName AS OwnerName
        FROM Opportunities o JOIN Clients c ON c.Id = o.ClientId JOIN Users u ON u.Id = o.OwnerId";

    public async Task<IEnumerable<Opportunity>> GetAllAsync()
    {
        using var c = db.Open();
        return await c.QueryAsync<Opportunity>(Select + " ORDER BY o.ExpectedClose, o.Title");
    }

    public async Task<IEnumerable<Opportunity>> ForClientAsync(int clientId)
    {
        using var c = db.Open();
        return await c.QueryAsync<Opportunity>(Select + " WHERE o.ClientId = @clientId ORDER BY o.CreatedAt DESC", new { clientId });
    }

    public async Task<Opportunity?> GetAsync(int id)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<Opportunity>(Select + " WHERE o.Id = @id", new { id });
    }

    public async Task AddAsync(Opportunity o)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"INSERT INTO Opportunities (ClientId, OwnerId, Title, Amount, Stage, ExpectedClose)
            VALUES (@ClientId, @OwnerId, @Title, @Amount, @Stage, @ExpectedClose)", o);
    }

    public async Task UpdateAsync(Opportunity o)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE Opportunities SET OwnerId = @OwnerId, Title = @Title, Amount = @Amount,
            Stage = @Stage, ExpectedClose = @ExpectedClose WHERE Id = @Id", o);
    }

    public async Task SetStageAsync(int id, string stage)
    {
        using var c = db.Open();
        await c.ExecuteAsync("UPDATE Opportunities SET Stage = @stage WHERE Id = @id", new { id, stage });
    }

    public async Task<IReadOnlyList<StageTotal>> TotalsAsync()
    {
        using var c = db.Open();
        var rows = (await c.QueryAsync<StageTotal>(
            "SELECT Stage, COUNT(*) AS [Count], SUM(Amount) AS Total FROM Opportunities GROUP BY Stage")).ToList();
        // Keep the pipeline order and include empty stages.
        return Opportunity.Stages
            .Select(s => rows.FirstOrDefault(r => r.Stage == s) ?? new StageTotal(s, 0, 0))
            .ToList();
    }
}
