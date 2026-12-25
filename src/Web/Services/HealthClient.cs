using Dapr.Client;

namespace CrmApp.Services;

// Checks each backing service's own /health endpoint through the Dapr sidecar (service invocation),
// the same path real traffic uses, rather than pinging each service's raw port directly.
public class HealthClient(DaprClient dapr) : IHealthClient
{
    private static readonly string[] AppIds = ["identity", "crm", "audit"];

    private record HealthDto(string status, string service);

    public async Task<List<ServiceHealth>> CheckAllAsync()
    {
        var results = new List<ServiceHealth> { new("web", true, "running") };
        foreach (var appId in AppIds)
        {
            try
            {
                var dto = await dapr.InvokeMethodAsync<HealthDto>(HttpMethod.Get, appId, "health");
                results.Add(new ServiceHealth(appId, dto.status == "healthy", dto.status));
            }
            catch (Exception ex)
            {
                results.Add(new ServiceHealth(appId, false, ex.Message));
            }
        }
        return results;
    }
}
