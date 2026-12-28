using Crm.Api.Models;
using Dapper;

namespace Crm.Api.Data;

public class ActivityRepository(Db db)
{
    private const string Select = @"SELECT a.*, c.Name AS ClientName,
        (SELECT COUNT(*) FROM TaskComments t WHERE t.ActivityId = a.Id) AS CommentCount FROM Activities a JOIN Clients c ON c.Id = a.ClientId";

    // userId = null returns the open tasks of everyone.
    public async Task<IEnumerable<Activity>> OpenAsync(int? userId)
    {
        using var c = db.Open();
        return await c.QueryAsync<Activity>(
            Select + " WHERE a.IsDone = 0 AND (@userId IS NULL OR a.AssignedToId = @userId) ORDER BY a.DueDate", new { userId });
    }

    public async Task<IEnumerable<Activity>> DoneAsync()
    {
        using var c = db.Open();
        return await c.QueryAsync<Activity>(Select + " WHERE a.IsDone = 1 ORDER BY a.CompletedAt DESC, a.Id DESC");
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

    public async Task<int> AddAsync(Activity a)
    {
        using var c = db.Open();
        return await c.ExecuteScalarAsync<int>(@"INSERT INTO Activities (ClientId, AssignedToId, Type, Subject, Notes, DueDate, IsDone)
            OUTPUT INSERTED.Id VALUES (@ClientId, @AssignedToId, @Type, @Subject, @Notes, @DueDate, @IsDone)", a);
    }

    public async Task UpdateAsync(Activity a, int? actorId)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE Activities SET AssignedToId = @AssignedToId, Type = @Type, Subject = @Subject,
            Notes = @Notes, DueDate = @DueDate, IsDone = @IsDone,
            CompletedAt = CASE WHEN @IsDone = 0 THEN NULL WHEN IsDone = 1 THEN CompletedAt ELSE SYSUTCDATETIME() END,
            CompletedById = CASE WHEN @IsDone = 0 THEN NULL WHEN IsDone = 1 THEN CompletedById ELSE @actorId END
            WHERE Id = @Id", new { a.Id, a.AssignedToId, a.Type, a.Subject, a.Notes, a.DueDate, a.IsDone, actorId });
    }

    public async Task CompleteAsync(int id, int? actorId)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE Activities SET IsDone = 1, CompletedAt = SYSUTCDATETIME(), CompletedById = @actorId
            WHERE Id = @id AND IsDone = 0", new { id, actorId });
    }

    public async Task<IEnumerable<TaskComment>> CommentsAsync(int activityId)
    {
        using var c = db.Open();
        return await c.QueryAsync<TaskComment>("SELECT * FROM TaskComments WHERE ActivityId = @activityId ORDER BY Id", new { activityId });
    }

    public async Task AddCommentAsync(int activityId, int authorId, string body)
    {
        using var c = db.Open();
        await c.ExecuteAsync("INSERT INTO TaskComments (ActivityId, AuthorId, Body) VALUES (@activityId, @authorId, @body)",
            new { activityId, authorId, body });
    }
}
