using Audit.Api.Models;
using Dapper;

namespace Audit.Api.Data;

public class AuditRepository(Db db)
{
    public async Task AddAsync(AuditEvent e)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"INSERT INTO AuditLog (Action, ActorEmail, ActorId, Entity, EntityId, Success, Details, At)
            VALUES (@Action, @ActorEmail, @ActorId, @Entity, @EntityId, @Success, @Details, @At)", e);
    }

    public async Task<IEnumerable<AuditLogEntry>> SearchAsync(string? actorEmail, string? action, DateTime? from, DateTime? to, bool? success)
    {
        using var c = db.Open();
        return await c.QueryAsync<AuditLogEntry>(@"SELECT TOP 500 * FROM AuditLog
            WHERE (@actorEmail IS NULL OR ActorEmail = @actorEmail)
              AND (@action IS NULL OR Action = @action)
              AND (@from IS NULL OR At >= @from)
              AND (@to IS NULL OR At < @to)
              AND (@success IS NULL OR Success = @success)
            ORDER BY At DESC", new { actorEmail, action, from, to, success });
    }
}
