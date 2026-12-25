using Dapper;
using Identity.Api.Models;

namespace Identity.Api.Data;

public class UserRepository(Db db)
{
    public async Task<bool> AnyAsync()
    {
        using var c = db.Open();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users") > 0;
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        using var c = db.Open();
        return await c.QueryAsync<User>("SELECT * FROM Users ORDER BY FullName");
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<User>("SELECT * FROM Users WHERE Id = @id", new { id });
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var c = db.Open();
        return await c.QuerySingleOrDefaultAsync<User>("SELECT * FROM Users WHERE Email = @email", new { email });
    }

    public async Task<int> AddAsync(User u)
    {
        using var c = db.Open();
        return await c.ExecuteScalarAsync<int>(@"INSERT INTO Users (FullName, Email, PasswordHash, Role, IsActive)
            OUTPUT INSERTED.Id VALUES (@FullName, @Email, @PasswordHash, @Role, @IsActive)", u);
    }

    // Creates the first administrator only if the table is still empty (safe if two requests arrive together).
    public async Task<bool> AddFirstAdminAsync(User u)
    {
        using var c = db.Open();
        return await c.ExecuteAsync(@"INSERT INTO Users (FullName, Email, PasswordHash, Role, IsActive)
                                      SELECT @FullName, @Email, @PasswordHash, 'Admin', 1
                                      WHERE NOT EXISTS (SELECT 1 FROM Users WITH (UPDLOCK, HOLDLOCK))", u) == 1;
    }

    public async Task UpdateAsync(User u)
    {
        using var c = db.Open();
        await c.ExecuteAsync(@"UPDATE Users SET FullName = @FullName, Email = @Email, PasswordHash = @PasswordHash,
                               Role = @Role, IsActive = @IsActive WHERE Id = @Id", u);
    }
}
