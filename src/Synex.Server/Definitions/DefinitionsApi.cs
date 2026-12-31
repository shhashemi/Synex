using System.Text.Json;
using Synex.Shared.GameDefinitions;

namespace Synex.Server.Definitions;

/// <summary>
/// The signed definitions published in one folder. The server only hands them
/// out; it never holds the private key. Read on every call, so publishing a
/// file needs no restart.
/// </summary>
public sealed class DefinitionStore(string directory, ILogger<DefinitionStore> logger)
{
    public const string FileSuffix = ".signed.json";

    public IReadOnlyList<SignedDefinition> List()
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var result = new List<SignedDefinition>();

        foreach (var path in Directory.EnumerateFiles(directory, "*" + FileSuffix))
        {
            try
            {
                var signed = JsonSerializer.Deserialize<SignedDefinition>(
                    File.ReadAllText(path), DefinitionsCli.JsonOptions);
                if (signed is { GameId: not null, Payload: not null, Signature: not null })
                {
                    result.Add(signed);
                    continue;
                }

                logger.LogWarning("Incomplete definition file {File}.", Path.GetFileName(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                logger.LogWarning(ex, "Unreadable definition file {File}.", Path.GetFileName(path));
            }
        }

        return result.OrderBy(d => d.GameId, StringComparer.Ordinal).ToList();
    }
}

/// <summary>Public, unauthenticated: the client updates definitions without an account.</summary>
public static class DefinitionsApi
{
    public static IServiceCollection AddDefinitionsApi(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var directory = Path.Combine(
            environment.ContentRootPath, configuration["Definitions:Directory"] ?? "definitions");

        return services.AddSingleton(provider =>
            new DefinitionStore(directory, provider.GetRequiredService<ILogger<DefinitionStore>>()));
    }

    public static void MapDefinitionsApi(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/definitions", (DefinitionStore store) =>
            store.List().Select(d => new DefinitionVersionInfo(d.GameId, d.DefinitionVersion)));

        // The id is only compared, never turned into a path.
        app.MapGet("/api/definitions/{gameId}", (string gameId, DefinitionStore store) =>
            store.List().FirstOrDefault(d => d.GameId == gameId) is { } signed
                ? Results.Ok(signed)
                : Results.NotFound());
    }
}
