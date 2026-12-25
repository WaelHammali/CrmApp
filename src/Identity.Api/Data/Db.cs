using System.Data;
using Microsoft.Data.SqlClient;

namespace Identity.Api.Data;

public class Db(IConfiguration config)
{
    // The base connection string (host, database, TrustServerCertificate) is not secret and lives in
    // appsettings.json. The password is read from SA_PASSWORD at runtime and never written to a file.
    private readonly string _cs = BuildConnectionString(config);

    private static string BuildConnectionString(IConfiguration config)
    {
        var baseCs = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");
        var builder = new SqlConnectionStringBuilder(baseCs);
        var password = Environment.GetEnvironmentVariable("SA_PASSWORD");
        if (!string.IsNullOrEmpty(password)) builder.Password = password;
        return builder.ConnectionString;
    }

    public IDbConnection Open() => new SqlConnection(_cs);
}
