namespace CrmApp.Services;

public record ServiceHealth(string AppId, bool IsHealthy, string? Detail);

public interface IHealthClient
{
    Task<List<ServiceHealth>> CheckAllAsync();
}
