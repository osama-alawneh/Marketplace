using Marketplace.Core.DTOs;
using Marketplace.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Authentication controller providing user registration, login, token refresh, and logout functionality.
/// Implements JWT-based authentication with HttpOnly refresh token cookies for security.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Registers a new user account with email and password.
    /// </summary>
    /// <param name="dto">Registration data including email, password, and display name</param>
    /// <returns>Authentication result with access token and user information</returns>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResultDto>> Register([FromBody] RegisterDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Validation failed",
                    ValidationErrors = ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )
                });
            }

            // Additional server-side validation
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Email and password are required"
                });
            }

            if (dto.Password != dto.ConfirmPassword)
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Passwords do not match"
                });
            }

            var result = await _authService.RegisterAsync(dto);

            if (!result.Success)
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = result.ErrorMessage
                });
            }

            // Set refresh token as HttpOnly cookie
            SetRefreshTokenCookie(result.RefreshToken);

            // Get user info for response
            var userDto = new UserDto
            {
                Id = result.UserId,
                Email = dto.Email,
                DisplayName = dto.DisplayName,
                IsAdmin = false
            };

            return Ok(new AuthResultDto
            {
                Success = true,
                AccessToken = result.AccessToken,
                User = userDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user registration");
            return StatusCode(500, new AuthResultDto
            {
                Success = false,
                Error = "An internal error occurred"
            });
        }
    }

    /// <summary>
    /// Authenticates a user with email and password.
    /// </summary>
    /// <param name="dto">Login credentials</param>
    /// <returns>Authentication result with access token and user information</returns>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResultDto>> Login([FromBody] LoginDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Validation failed",
                    ValidationErrors = ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )
                });
            }

            // Additional server-side validation
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Email and password are required"
                });
            }

            var result = await _authService.LoginAsync(dto);

            if (!result.Success)
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = result.ErrorMessage
                });
            }

            // Set refresh token as HttpOnly cookie
            SetRefreshTokenCookie(result.RefreshToken);

            // Get user repository to fetch user details for response
            var userRepository = HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = await userRepository.GetUserByIdAsync(result.UserId);

            var userDto = new UserDto
            {
                Id = user!.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                IsAdmin = user.IsAdmin,
                CreatedAt = user.CreatedAt
            };

            return Ok(new AuthResultDto
            {
                Success = true,
                AccessToken = result.AccessToken,
                User = userDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user login");
            return StatusCode(500, new AuthResultDto
            {
                Success = false,
                Error = "An internal error occurred"
            });
        }
    }

    /// <summary>
    /// Refreshes an expired access token using the HttpOnly refresh token cookie.
    /// </summary>
    /// <returns>New access token and user information</returns>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResultDto>> RefreshToken()
    {
        try
        {
            var refreshToken = Request.Cookies["refreshToken"];
            
            if (string.IsNullOrEmpty(refreshToken))
            {
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = "Refresh token not found"
                });
            }

            var result = await _authService.RefreshTokenAsync(refreshToken);

            if (!result.Success)
            {
                // Clear invalid refresh token cookie
                ClearRefreshTokenCookie();
                
                return BadRequest(new AuthResultDto
                {
                    Success = false,
                    Error = result.ErrorMessage
                });
            }

            // Set new refresh token as HttpOnly cookie
            SetRefreshTokenCookie(result.RefreshToken);

            // Get user details for response
            var userRepository = HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = await userRepository.GetUserByIdAsync(result.UserId);

            var userDto = new UserDto
            {
                Id = user!.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                IsAdmin = user.IsAdmin,
                CreatedAt = user.CreatedAt
            };

            return Ok(new AuthResultDto
            {
                Success = true,
                AccessToken = result.AccessToken,
                User = userDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, new AuthResultDto
            {
                Success = false,
                Error = "An internal error occurred"
            });
        }
    }

    /// <summary>
    /// Logs out the current user by revoking the refresh token and clearing cookies.
    /// </summary>
    /// <returns>Success message</returns>
    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult> Logout()
    {
        try
        {
            var refreshToken = Request.Cookies["refreshToken"];
            
            if (!string.IsNullOrEmpty(refreshToken))
            {
                await _authService.RevokeTokenAsync(refreshToken);
            }

            // Clear refresh token cookie
            ClearRefreshTokenCookie();

            return Ok(new { success = true, message = "Logged out successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            // Still return success - logout should always appear to succeed from user perspective
            ClearRefreshTokenCookie();
            return Ok(new { success = true, message = "Logged out successfully" });
        }
    }

    /// <summary>
    /// Gets the current authenticated user's information.
    /// </summary>
    /// <returns>Current user information</returns>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        try
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return BadRequest(new { error = "Invalid user ID in token" });
            }

            var userRepository = HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = await userRepository.GetUserByIdAsync(userId);

            if (user == null)
            {
                return NotFound(new { error = "User not found" });
            }

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                IsAdmin = user.IsAdmin,
                CreatedAt = user.CreatedAt
            };

            return Ok(userDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user");
            return StatusCode(500, new { error = "An internal error occurred" });
        }
    }

    private void SetRefreshTokenCookie(string refreshToken)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps, // Automatically detect HTTPS
            SameSite = SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddDays(7),
            Path = "/"
        };

        Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
    }

    private void ClearRefreshTokenCookie()
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps, // Automatically detect HTTPS
            SameSite = SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddDays(-1),
            Path = "/"
        };

        Response.Cookies.Append("refreshToken", "", cookieOptions);
    }
}