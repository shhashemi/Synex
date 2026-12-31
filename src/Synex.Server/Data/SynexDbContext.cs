using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Synex.Server.Data;

public sealed class SynexDbContext(DbContextOptions<SynexDbContext> options) : DbContext(options)
{
    public DbSet<Plan> Plans => Set<Plan>();

    public DbSet<User> Users => Set<User>();

    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Profile> Profiles => Set<Profile>();

    public DbSet<ShareCode> ShareCodes => Set<ShareCode>();

    public DbSet<Ad> Ads => Set<Ad>();

    public DbSet<AdEvent> AdEvents => Set<AdEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Plan>(plan =>
        {
            plan.Property(p => p.Id).ValueGeneratedNever();
            plan.Property(p => p.Name).HasMaxLength(50);

            // Starting limits; changed later through the admin panel.
            plan.HasData(
                new Plan { Id = Plan.FreeId, Name = "Free", MaxProfiles = 5, MaxGameAccounts = 2, ShowsAds = true },
                new Plan { Id = Plan.ProId, Name = "Pro", MaxProfiles = 100, MaxGameAccounts = 20, ShowsAds = false });
        });

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).HasMaxLength(254);
            user.Property(u => u.GoogleSubject).HasMaxLength(255);
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.GoogleSubject).IsUnique();
            user.HasOne(u => u.Plan).WithMany().HasForeignKey(u => u.PlanId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailOtp>(otp =>
        {
            otp.Property(o => o.Email).HasMaxLength(254);
            otp.Property(o => o.CodeHash).HasMaxLength(128);
            otp.HasIndex(o => o.Email);
        });

        modelBuilder.Entity<RefreshToken>(token =>
        {
            token.Property(t => t.TokenHash).HasMaxLength(128);
            token.HasIndex(t => t.TokenHash).IsUnique();
        });

        modelBuilder.Entity<Profile>(profile =>
        {
            profile.Property(p => p.GameId).HasMaxLength(32);
            profile.Property(p => p.Name).HasMaxLength(100);
            profile.HasOne(p => p.Owner).WithMany().HasForeignKey(p => p.OwnerId);
        });

        modelBuilder.Entity<ShareCode>(share =>
        {
            share.Property(s => s.Code).HasMaxLength(6);

            // Unique among codes that are not revoked. Valid in SQLite and PostgreSQL.
            share.HasIndex(s => s.Code).IsUnique().HasFilter("\"RevokedAtUtc\" IS NULL");
        });

        modelBuilder.Entity<Ad>(ad =>
        {
            ad.Property(a => a.Title).HasMaxLength(100);
            ad.Property(a => a.ImageUrl).HasMaxLength(2048);
            ad.Property(a => a.TargetUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<AdEvent>().HasIndex(e => new { e.AdId, e.OccurredAtUtc });

        // SQLite cannot compare or sort DateTimeOffset, so store it as a number there.
        if (Database.IsSqlite())
        {
            var converter = new DateTimeOffsetToBinaryConverter();
            var properties = modelBuilder.Model.GetEntityTypes()
                .SelectMany(e => e.GetProperties())
                .Where(p => p.ClrType == typeof(DateTimeOffset) || p.ClrType == typeof(DateTimeOffset?));

            foreach (var property in properties)
            {
                property.SetValueConverter(converter);
            }
        }
    }
}
