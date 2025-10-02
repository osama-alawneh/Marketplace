using Marketplace.Core.DTOs;
using Marketplace.Core.Entities;
using Marketplace.Core.Interfaces;

namespace Marketplace.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _passwordHasher = passwordHasher;
    }

    public async Task<AuthResult> RegisterAsync(RegisterDto dto)
    {
        try
        {
            // Check if user already exists
            var existingUser = await _userRepository.GetUserByEmailAsync(dto.Email);
            if (existingUser != null)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "A user with this email already exists."
                };
            }

            // Create new user
            var user = new User
            {
                Email = dto.Email.ToLowerInvariant(),
                DisplayName = dto.DisplayName,
                PasswordHash = _passwordHasher.HashPassword(dto.Password),
                IsAdmin = false // New users are not admin by default
            };

            var userId = await _userRepository.CreateUserAsync(user);
            user.Id = userId;

            // Generate tokens
            var accessToken = _jwtTokenService.GenerateAccessToken(user);
            var refreshToken = _jwtTokenService.GenerateRefreshToken();

            // Store refresh token
            var refreshTokenEntity = new RefreshToken
            {
                UserId = userId,
                Token = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(7), // 7 days from JWT settings
                IsRevoked = false
            };

            await _userRepository.CreateRefreshTokenAsync(refreshTokenEntity);

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                UserId = userId
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                ErrorMessage = "An error occurred during registration."
            };
        }
    }

    public async Task<AuthResult> LoginAsync(LoginDto dto)
    {
        try
        {
            // Find user by email
            var user = await _userRepository.GetUserByEmailAsync(dto.Email.ToLowerInvariant());
            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "Invalid email or password."
                };
            }

            // Verify password
            if (!_passwordHasher.VerifyPassword(dto.Password, user.PasswordHash))
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "Invalid email or password."
                };
            }

            // Generate tokens
            var accessToken = _jwtTokenService.GenerateAccessToken(user);
            var refreshToken = _jwtTokenService.GenerateRefreshToken();

            // Store refresh token
            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            await _userRepository.CreateRefreshTokenAsync(refreshTokenEntity);

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                UserId = user.Id
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                ErrorMessage = "An error occurred during login."
            };
        }
    }

    public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
    {
        try
        {
            // Validate refresh token
            var storedToken = await _userRepository.GetRefreshTokenAsync(refreshToken);
            if (storedToken == null)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "Invalid or expired refresh token."
                };
            }

            // Get user
            var user = await _userRepository.GetUserByIdAsync(storedToken.UserId);
            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "User not found."
                };
            }

            // Revoke old refresh token
            await _userRepository.RevokeRefreshTokenAsync(refreshToken);

            // Generate new tokens
            var newAccessToken = _jwtTokenService.GenerateAccessToken(user);
            var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

            // Store new refresh token
            var newRefreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = newRefreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            await _userRepository.CreateRefreshTokenAsync(newRefreshTokenEntity);

            return new AuthResult
            {
                Success = true,
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                UserId = user.Id
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                ErrorMessage = "An error occurred during token refresh."
            };
        }
    }

    public async Task RevokeTokenAsync(string refreshToken)
    {
        try
        {
            await _userRepository.RevokeRefreshTokenAsync(refreshToken);
        }
        catch (Exception ex)
        {
            // Log error but don't throw - logout should always succeed from user perspective
        }
    }
}