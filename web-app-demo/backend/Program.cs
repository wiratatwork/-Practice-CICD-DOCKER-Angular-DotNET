using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using BackendApi.Data;
using BackendApi.Models;
using BackendApi.Services;
using BackendApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

// Add DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Authentication Services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITodoService, TodoService>();

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = secretKey,
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp",
        policy =>
        {
            policy.WithOrigins("http://localhost:4200")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowAngularApp");

// Apply migrations and seed database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    
    // Apply migrations
    try
    {
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Migration error: {ex.Message}");
    }
    
    // Seed test data
    await DatabaseSeeder.SeedAsync(context);
}

app.UseAuthentication();
app.UseAuthorization();

// Add revoked token middleware after authentication
app.UseMiddleware<RevokedTokenMiddleware>();

// Auth Endpoints
app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService) =>
{
    var response = await authService.LoginAsync(request);
    return response.Success ? Results.Ok(response) : Results.Unauthorized();
})
.WithName("Login")
.AllowAnonymous();

app.MapPost("/api/auth/refresh", async (RefreshTokenRequest request, IAuthService authService) =>
{
    var response = await authService.RefreshTokenAsync(request.RefreshToken);
    return response.Success ? Results.Ok(response) : Results.Unauthorized();
})
.WithName("RefreshToken")
.AllowAnonymous();

app.MapGet("/api/auth/me", async (HttpContext context, IAuthService authService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    var user = await authService.GetUserAsync(userId);
    return user != null ? Results.Ok(user) : Results.NotFound();
})
.WithName("GetCurrentUser")
.RequireAuthorization();

app.MapPost("/api/auth/logout", async (RefreshTokenRequest request, HttpContext context, IAuthService authService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    // Get access token from Authorization header
    var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
    if (authHeader?.StartsWith("Bearer ") == true)
    {
        var accessToken = authHeader["Bearer ".Length..];
        await authService.RevokeAccessTokenAsync(accessToken, userId);
    }

    // Revoke refresh token
    if (!string.IsNullOrEmpty(request.RefreshToken))
    {
        await authService.RevokeRefreshTokenAsync(request.RefreshToken);
    }

    return Results.Ok(new { Message = "Logout successful" });
})
.WithName("Logout")
.RequireAuthorization();

app.MapGet("/api/values", (IConfiguration config) =>
{
    var welcomeMessage = config.GetValue<string>("AppSettings:WelcomeMessage") ?? "Default Welcome Message";
    var values = new[] { "Value 1", "Value 2", "Value 3", "Value 4", "Value 5" };
    return Results.Ok(new { Message = welcomeMessage, Data = values });
})
.WithName("GetValues");

// Todo Endpoints
app.MapGet("/api/todos", async (HttpContext context, ITodoService todoService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    var todos = await todoService.GetUserTodosAsync(userId);
    return Results.Ok(new TodoItemResponse { Success = true, Items = todos });
})
.WithName("GetAllTodos")
.RequireAuthorization();

app.MapGet("/api/todos/{id}", async (Guid id, HttpContext context, ITodoService todoService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    var todo = await todoService.GetTodoByIdAsync(id, userId);
    if (todo == null)
        return Results.NotFound(new TodoItemResponse { Success = false, Message = "Todo not found" });

    return Results.Ok(new TodoItemResponse { Success = true, Data = todo });
})
.WithName("GetTodoById")
.RequireAuthorization();

app.MapPost("/api/todos", async (CreateTodoItemRequest request, HttpContext context, ITodoService todoService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    if (string.IsNullOrWhiteSpace(request.Title))
        return Results.BadRequest(new TodoItemResponse { Success = false, Message = "Title is required" });

    var todo = await todoService.CreateTodoAsync(userId, request);
    return Results.Created($"/api/todos/{todo.Id}", new TodoItemResponse { Success = true, Data = todo });
})
.WithName("CreateTodo")
.RequireAuthorization();

app.MapPut("/api/todos/{id}", async (Guid id, UpdateTodoItemRequest request, HttpContext context, ITodoService todoService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    var todo = await todoService.UpdateTodoAsync(id, userId, request);
    if (todo == null)
        return Results.NotFound(new TodoItemResponse { Success = false, Message = "Todo not found" });

    return Results.Ok(new TodoItemResponse { Success = true, Data = todo });
})
.WithName("UpdateTodo")
.RequireAuthorization();

app.MapDelete("/api/todos/{id}", async (Guid id, HttpContext context, ITodoService todoService) =>
{
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
    {
        return Results.Unauthorized();
    }

    var success = await todoService.DeleteTodoAsync(id, userId);
    if (!success)
        return Results.NotFound(new TodoItemResponse { Success = false, Message = "Todo not found" });

    return Results.Ok(new TodoItemResponse { Success = true, Message = "Todo deleted successfully" });
})
.WithName("DeleteTodo")
.RequireAuthorization();

app.Run();
