using Dapper;
using Marketplace.Core.Entities;
using Marketplace.Core.Interfaces;

namespace Marketplace.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("Email = @Email");
        
        var template = builder.AddTemplate(@"
            SELECT Id, Email, PasswordHash, DisplayName, IsAdmin, CreatedAt, UpdatedAt
            FROM Users 
            /**where**/");

        return await connection.QueryFirstOrDefaultAsync<User>(template.RawSql, new { Email = email });
    }

    public async Task<User?> GetUserByIdAsync(Guid id)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("Id = @Id");
        
        var template = builder.AddTemplate(@"
            SELECT Id, Email, PasswordHash, DisplayName, IsAdmin, CreatedAt, UpdatedAt
            FROM Users 
            /**where**/");

        return await connection.QueryFirstOrDefaultAsync<User>(template.RawSql, new { Id = id });
    }

    public async Task<Guid> CreateUserAsync(User user)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        var template = builder.AddTemplate(@"
            INSERT INTO Users (Id, Email, PasswordHash, DisplayName, IsAdmin, CreatedAt)
            VALUES (@Id, @Email, @PasswordHash, @DisplayName, @IsAdmin, @CreatedAt);
            SELECT @Id;");

        user.Id = Guid.NewGuid();
        user.CreatedAt = DateTime.UtcNow;

        await connection.ExecuteAsync(template.RawSql, user);
        return user.Id;
    }

    public async Task UpdateUserAsync(User user)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("Id = @Id");
        
        var template = builder.AddTemplate(@"
            UPDATE Users 
            SET Email = @Email, 
                PasswordHash = @PasswordHash, 
                DisplayName = @DisplayName, 
                IsAdmin = @IsAdmin, 
                UpdatedAt = @UpdatedAt
            /**where**/");

        user.UpdatedAt = DateTime.UtcNow;
        await connection.ExecuteAsync(template.RawSql, user);
    }

    public async Task<Guid> CreateRefreshTokenAsync(RefreshToken refreshToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            INSERT INTO RefreshTokens (Id, UserId, Token, ExpiresAt, IsRevoked, CreatedAt)
            VALUES (@Id, @UserId, @Token, @ExpiresAt, @IsRevoked, @CreatedAt);
            SELECT @Id;";

        refreshToken.Id = Guid.NewGuid();
        refreshToken.CreatedAt = DateTime.UtcNow;

        await connection.ExecuteAsync(sql, refreshToken);
        return refreshToken.Id;
    }

    public async Task<RefreshToken?> GetRefreshTokenAsync(string token)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("Token = @Token");
        builder.Where("IsRevoked = 0");
        builder.Where("ExpiresAt > @Now");
        
        var template = builder.AddTemplate(@"
            SELECT Id, UserId, Token, ExpiresAt, IsRevoked, CreatedAt
            FROM RefreshTokens 
            /**where**/");

        return await connection.QueryFirstOrDefaultAsync<RefreshToken>(template.RawSql, 
            new { Token = token, Now = DateTime.UtcNow });
    }

    public async Task RevokeRefreshTokenAsync(string token)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("Token = @Token");
        
        var template = builder.AddTemplate(@"
            UPDATE RefreshTokens 
            SET IsRevoked = 1 
            /**where**/");

        await connection.ExecuteAsync(template.RawSql, new { Token = token });
    }

    public async Task CleanupExpiredRefreshTokensAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        builder.Where("ExpiresAt < @Now OR IsRevoked = 1");
        
        var template = builder.AddTemplate(@"
            DELETE FROM RefreshTokens 
            /**where**/");

        await connection.ExecuteAsync(template.RawSql, new { Now = DateTime.UtcNow });
    }
}