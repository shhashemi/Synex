using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Synex.Server.Data;

/// <summary>
/// Chooses the database from configuration: <c>Database:Provider</c> is
/// "Sqlite" (development) or "Postgres", with <c>ConnectionStrings:Synex</c>.
/// Migrations exist for PostgreSQL only; a SQLite database is created from
/// the current model, so delete the file after a schema change.
/// </summary>
public static class DatabaseSetup
{
    public static IServiceCollection AddSynexDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"];
        var connectionString = configuration.GetConnectionString("Synex");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Synex is not configured.");
        }

        return services.AddDbContext<SynexDbContext>(options =>
        {
            if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                throw new InvalidOperationException("Database:Provider must be \"Sqlite\" or \"Postgres\".");
            }
        });
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SynexDbContext>();

        if (context.Database.IsSqlite())
        {
            await context.Database.EnsureCreatedAsync();
            return;
        }

        if (!context.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException("No migrations in this build; see docs/PROGRESS.md.");
        }

        await context.Database.MigrateAsync();
    }
}

/// <summary>Used by <c>dotnet ef</c> only. Adding a migration does not connect to a server.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SynexDbContext>
{
    public SynexDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SynexDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__Synex") ?? "Host=localhost;Database=synex")
            .Options);
}
