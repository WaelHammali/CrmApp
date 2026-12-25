using Crm.Api.Models;
using Dapper;

namespace Crm.Api.Data;

public class ContactRepository(Db db)
{
    public async Task<IEnumerable<Contact>> ForClientAsync(int clientId)
    {
        using var c = db.Open();
        return await c.QueryAsync<Contact>("SELECT * FROM Contacts WHERE ClientId = @clientId ORDER BY FullName", new { clientId });
    }

    public async Task<Contact?> GetAsync(int id)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<Contact>("SELECT * FROM Contacts WHERE Id = @id", new { id });
    }

    public async Task<int> AddAsync(Contact x)
    {
        using var c = db.Open();
        return await c.ExecuteScalarAsync<int>(@"INSERT INTO Contacts (ClientId, FullName, Email, Phone, JobTitle)
            OUTPUT INSERTED.Id VALUES (@ClientId, @FullName, @Email, @Phone, @JobTitle)", x);
    }

    public async Task UpdateAsync(Contact x)
    {
        using var c = db.Open();
        await c.ExecuteAsync("UPDATE Contacts SET FullName = @FullName, Email = @Email, Phone = @Phone, JobTitle = @JobTitle WHERE Id = @Id", x);
    }

    public async Task DeleteAsync(int id)
    {
        using var c = db.Open();
        await c.ExecuteAsync("DELETE FROM Contacts WHERE Id = @id", new { id });
    }
}
