using CrmApp.Models;

namespace CrmApp.Services;

public interface IIdentityClient
{
    Task<bool> AnyAsync();
    Task<List<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task<User> CreateFirstAdminAsync(string fullName, string email, string password);
    Task<(bool Ok, string? Error, User? User)> CreateAsync(string fullName, string email, string password, string role, bool isActive);
    Task<(bool Ok, string? Error, User? User)> UpdateAsync(int id, string fullName, string email, string role, bool isActive, string? newPassword);
    Task<IdentityClient.VerifyResult> VerifyAsync(string email, string password);
    Task<IdentityClient.StampInfo?> GetStampAsync(int id);
    Task<List<ApiToken>> TokensForUserAsync(int userId);
    Task<IdentityClient.GenerateTokenResult> GenerateTokenAsync(int userId, string label);
    Task RevokeTokenAsync(int userId, int tokenId);
}
