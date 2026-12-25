using System.Security.Cryptography;
using CrmApp.Models;
using Dapper;

namespace CrmApp.Data;

public class TokenRepository(Db db)
{
    public async Task<IEnumerable<ApiToken>> ForUserAsync(int userId)
    {
        using var c = db.Open();
        return await c.QueryAsync<ApiToken>(
            "SELECT * FROM ApiTokens WHERE UserId = @userId ORDER BY CreatedAt DESC", new { userId });
    }

    // Returns the raw token; only this call ever sees it, since only the hash is stored.
    public async Task<string> GenerateAsync(int userId, string label)
    {
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(raw)));
        using var c = db.Open();
        await c.ExecuteAsync(@"INSERT INTO ApiTokens (UserId, Label, TokenHash)
                               VALUES (@userId, @label, @hash)", new { userId, label, hash });
        return raw;
    }

    public async Task RevokeAsync(int id, int userId)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE ApiTokens SET RevokedAt = SYSUTCDATETIME()
                               WHERE Id = @id AND UserId = @userId AND RevokedAt IS NULL", new { id, userId });
    }
}
