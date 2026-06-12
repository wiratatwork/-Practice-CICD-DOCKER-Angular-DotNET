using BackendApi.Models;

namespace BackendApi.Data;

public class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // Check if data already exists
        if (context.Users.Any())
            return;

        var testUser = new User
        {
            Email = "test@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Users.Add(testUser);
        await context.SaveChangesAsync();
    }
}
