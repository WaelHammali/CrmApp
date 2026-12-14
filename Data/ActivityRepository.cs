using CrmApp.Models;
using Dapper;

namespace CrmApp.Data;

public class ActivityRepository(Db db)
{
    private const string Select = @"SELECT a.*, c.Name AS ClientName, u.FullName AS AssignedName
        FROM Activities a JOIN Clients c ON c.Id = a.ClientId JOIN Users u ON u.Id = a.AssignedToId";

    // userId = null returns the open tasks of everyone.
    public async Task<IEnumerable<Activity>> OpenAsync(int? userId)
    {
        using var c = db.Open();
        return await c.QueryAsync<Activity>(
            Select + " WHERE a.IsDone = 0 AND (@userId IS NULL OR a.AssignedToId = @userId) ORDER BY a.DueDate", new { userId });
    }

    public async Task<IEnumerable<Activity>> ForClientAsync(int clientId)
    {
        using var c = db.Open();
        return await c.QueryAsync<Activity>(Select + " WHERE a.ClientId = @clientId ORDER BY a.IsDone, a.DueDate DESC", new { clientId });
    }

    public async Task<Activity?> GetAsync(int id)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<Activity>(Select + " WHERE a.Id = @id", new { id });
    }

    public async Task AddAsync(Activity a)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"INSERT INTO Activities (ClientId, AssignedToId, Type, Subject, Notes, DueDate, IsDone)
            VALUES (@ClientId, @AssignedToId, @Type, @Subject, @Notes, @DueDate, @IsDone)", a);
    }

    public async Task UpdateAsync(Activity a)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE Activities SET AssignedToId = @AssignedToId, Type = @Type, Subject = @Subject,
            Notes = @Notes, DueDate = @DueDate, IsDone = @IsDone WHERE Id = @Id", a);
    }

    public async Task CompleteAsync(int id)
    {
        using var c = db.Open();
        await c.ExecuteAsync("UPDATE Activities SET IsDone = 1 WHERE Id = @id", new { id });
    }
}
