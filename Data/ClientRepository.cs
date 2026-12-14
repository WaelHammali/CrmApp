using CrmApp.Models;
using Dapper;

namespace CrmApp.Data;

public class ClientRepository(Db db)
{
    public async Task<IEnumerable<Client>> SearchAsync(string? q)
    {
        using var c = db.Open();
        var pattern = string.IsNullOrWhiteSpace(q)
            ? null
            : "%" + q.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return await c.QueryAsync<Client>(@"SELECT * FROM Clients
            WHERE @pattern IS NULL OR Name LIKE @pattern OR Email LIKE @pattern OR City LIKE @pattern
            ORDER BY Name", new { pattern });
    }

    public async Task<Client?> GetAsync(int id)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<Client>("SELECT * FROM Clients WHERE Id = @id", new { id });
    }

    public async Task<int> AddAsync(Client x)
    {
        using var c = db.Open();
        return await c.ExecuteScalarAsync<int>(@"INSERT INTO Clients (Name, Email, Phone, City)
            OUTPUT INSERTED.Id VALUES (@Name, @Email, @Phone, @City)", x);
    }

    public async Task UpdateAsync(Client x)
    {
        using var c = db.Open();
        await c.ExecuteAsync("UPDATE Clients SET Name = @Name, Email = @Email, Phone = @Phone, City = @City WHERE Id = @Id", x);
    }

    public async Task DeleteAsync(int id)
    {
        using var c = db.Open();
        await c.ExecuteAsync("DELETE FROM Clients WHERE Id = @id", new { id });
    }

    public async Task<DashboardStats> StatsAsync()
    {
        using var c = db.Open();
        return new DashboardStats(
            await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Clients"),
            await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Contacts"),
            await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE IsActive = 1"));
    }
}
