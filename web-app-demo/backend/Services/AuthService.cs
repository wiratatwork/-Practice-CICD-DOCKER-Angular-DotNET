using BackendApi.Data;
using BackendApi.Models;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace BackendApi.Services;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task<UserDto?> GetUserAsync(Guid userId);
    Task RevokeRefreshTokenAsync(string refreshToken);
    Task RevokeAccessTokenAsync(string accessToken, Guid userId);
    Task<bool> IsAccessTokenRevokedAsync(string accessToken);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext dbContext, ITokenService tokenService, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _configuration = configuration;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Email and password are required"
                };
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            // Verify password
            bool isPasswordValid = false;
            try
            {
                isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"BCrypt verification error: {ex.Message}");
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            if (!isPasswordValid)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            var accessToken = _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var refreshTokenExpiry = DateTime.UtcNow.AddDays(
                Convert.ToInt32(_configuration["JwtSettings:RefreshTokenExpiresInDays"]));

            // Save refresh token
            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                ExpiresAt = refreshTokenExpiry
            };

            _dbContext.RefreshTokens.Add(refreshTokenEntity);
            await _dbContext.SaveChangesAsync();

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful",
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = new UserDto { Id = user.Id, Email = user.Email }
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"LoginAsync error: {ex.Message}");
            return new AuthResponse
            {
                Success = false,
                Message = "Login failed. Please try again later."
            };
        }
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        try
        {
            var storedToken = await _dbContext.RefreshTokens
                .Include(rt => rt.User)
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken && !rt.IsRevoked);

            if (storedToken == null || storedToken.ExpiresAt < DateTime.UtcNow)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid or expired refresh token"
                };
            }

            var user = storedToken.User!;
            var newAccessToken = _tokenService.GenerateAccessToken(user);
            var newRefreshToken = _tokenService.GenerateRefreshToken();
            var newRefreshTokenExpiry = DateTime.UtcNow.AddDays(
                Convert.ToInt32(_configuration["JwtSettings:RefreshTokenExpiresInDays"]));

            // Revoke old refresh token and create new one
            storedToken.IsRevoked = true;
            
            var newRefreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = newRefreshToken,
                ExpiresAt = newRefreshTokenExpiry
            };

            _dbContext.RefreshTokens.Add(newRefreshTokenEntity);
            await _dbContext.SaveChangesAsync();

            return new AuthResponse
            {
                Success = true,
                Message = "Token refreshed successfully",
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                User = new UserDto { Id = user.Id, Email = user.Email }
            };
        }
        catch (Exception ex)
        {
            return new AuthResponse
            {
                Success = false,
                Message = $"Token refresh failed: {ex.Message}"
            };
        }
    }

    public async Task<UserDto?> GetUserAsync(Guid userId)
    {
        var user = await _dbContext.Users.FindAsync(userId);
        if (user == null)
            return null;

        return new UserDto { Id = user.Id, Email = user.Email };
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken)
    {
        var token = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token != null)
        {
            token.IsRevoked = true;
            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task RevokeAccessTokenAsync(string accessToken, Guid userId)
    {
        // Extract expiry from JWT (simplified - just store token with approximate expiry)
        var expiresAt = DateTime.UtcNow.AddMinutes(15); // Assuming 15 min expiry

        var revokedToken = new RevokedAccessToken
        {
            Id = Guid.NewGuid(),
            Token = accessToken,
            UserId = userId,
            RevokedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        };

        _dbContext.RevokedAccessTokens.Add(revokedToken);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> IsAccessTokenRevokedAsync(string accessToken)
    {
        var revokedToken = await _dbContext.RevokedAccessTokens
            .FirstOrDefaultAsync(rt => rt.Token == accessToken && rt.ExpiresAt > DateTime.UtcNow);

        return revokedToken != null;
    }
}
