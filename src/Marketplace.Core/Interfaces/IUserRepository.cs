using Marketplace.Core.Entities;

namespace Marketplace.Core.Interfaces;

public interface IUserRepository
{
    Task<User?> GetUserByEmailAsync(string email);
    Task<User?> GetUserByIdAsync(Guid id);
    Task<Guid> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);
    Task<Guid> CreateRefreshTokenAsync(RefreshToken refreshToken);
    Task<RefreshToken?> GetRefreshTokenAsync(string token);
    Task RevokeRefreshTokenAsync(string token);
    Task CleanupExpiredRefreshTokensAsync();
}