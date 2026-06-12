using BackendApi.Services;
using System.IdentityModel.Tokens.Jwt;

namespace BackendApi.Middleware;

public class RevokedTokenMiddleware
{
    private readonly RequestDelegate _next;

    public RevokedTokenMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        
        if (authHeader?.StartsWith("Bearer ") == true)
        {
            var token = authHeader["Bearer ".Length..];
            
            // Get user ID from claims (if already authenticated)
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                
                if (Guid.TryParse(userIdClaim, out var userId))
                {
                    var isRevoked = await authService.IsAccessTokenRevokedAsync(token);
                    if (isRevoked)
                    {
                        context.Response.StatusCode = 401;
                        await context.Response.WriteAsJsonAsync(new { message = "Token has been revoked" });
                        return;
                    }
                }
            }
        }

        await _next(context);
    }
}
