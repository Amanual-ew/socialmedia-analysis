using Microsoft.EntityFrameworkCore;
using SocialAnalytics.Api.Models;

namespace SocialAnalytics.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<SocialAccount> SocialAccounts => Set<SocialAccount>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostMetric> PostMetrics => Set<PostMetric>();
    public DbSet<AccountMetric> AccountMetrics => Set<AccountMetric>();
    public DbSet<Upload> Uploads => Set<Upload>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Client>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Industry).HasMaxLength(100);
            e.HasIndex(x => new { x.UserId, x.Name }).IsUnique();

            e.HasOne(x => x.User)
                .WithMany(u => u.Clients)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialAccount>(e =>
        {
            e.Property(x => x.Platform).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.AccountName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ExternalId).HasMaxLength(100);
            e.HasIndex(x => new { x.ClientId, x.Platform, x.AccountName }).IsUnique();

            e.HasOne(x => x.Client)
                .WithMany(c => c.Accounts)
                .HasForeignKey(x => x.ClientId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Post>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ExternalId).HasMaxLength(100);
            e.Property(x => x.Url).HasMaxLength(2048);
            e.HasIndex(x => new { x.SocialAccountId, x.PublishedAt });

            // Unique per account when an external id exists. Postgres allows many NULLs in a unique index.
            e.HasIndex(x => new { x.SocialAccountId, x.ExternalId }).IsUnique();

            e.HasOne(x => x.SocialAccount)
                .WithMany(a => a.Posts)
                .HasForeignKey(x => x.SocialAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PostMetric>(e =>
        {
            // One snapshot per post per day.
            e.HasIndex(x => new { x.PostId, x.CapturedOn }).IsUnique();

            e.HasOne(x => x.Post)
                .WithMany(p => p.Metrics)
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountMetric>(e =>
        {
            // One snapshot per account per day.
            e.HasIndex(x => new { x.SocialAccountId, x.Date }).IsUnique();

            e.HasOne(x => x.SocialAccount)
                .WithMany(a => a.DailyMetrics)
                .HasForeignKey(x => x.SocialAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Upload>(e =>
        {
            e.Property(x => x.Platform).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.ErrorMessage).HasMaxLength(2000);

            e.HasOne(x => x.User)
                .WithMany(u => u.Uploads)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.SocialAccount)
                .WithMany()
                .HasForeignKey(x => x.SocialAccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
