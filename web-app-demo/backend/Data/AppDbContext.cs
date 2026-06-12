using Microsoft.EntityFrameworkCore;
using BackendApi.Models;

namespace BackendApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<TodoItem> TodoItems { get; set; }
    public DbSet<RevokedAccessToken> RevokedAccessTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>()
            .HasKey(u => u.Id);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(255);

        modelBuilder.Entity<User>()
            .Property(u => u.PasswordHash)
            .IsRequired();

        // RefreshToken configuration
        modelBuilder.Entity<RefreshToken>()
            .HasKey(rt => rt.Id);

        modelBuilder.Entity<RefreshToken>()
            .HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RefreshToken>()
            .Property(rt => rt.Token)
            .IsRequired();

        // TodoItem configuration
        modelBuilder.Entity<TodoItem>()
            .HasKey(t => t.Id);

        modelBuilder.Entity<TodoItem>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TodoItem>()
            .Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(255);

        modelBuilder.Entity<TodoItem>()
            .Property(t => t.Description)
            .HasMaxLength(1000);

        modelBuilder.Entity<TodoItem>()
            .HasIndex(t => t.UserId);

        // RevokedAccessToken configuration
        modelBuilder.Entity<RevokedAccessToken>()
            .HasKey(rat => rat.Id);

        modelBuilder.Entity<RevokedAccessToken>()
            .Property(rat => rat.Token)
            .IsRequired();

        modelBuilder.Entity<RevokedAccessToken>()
            .HasIndex(rat => rat.Token);

        modelBuilder.Entity<RevokedAccessToken>()
            .HasIndex(rat => rat.UserId);
    }
}
