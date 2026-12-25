using System.Data;
using Microsoft.Data.SqlClient;

namespace CrmApp.Data;

public class Db(IConfiguration config)
{
    private readonly string _cs = config.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

    // Dapper opens and closes the connection itself; callers only dispose it.
    public IDbConnection Open() => new SqlConnection(_cs);
}
