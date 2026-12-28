using System.Security.Cryptography;
using System.Text.Json;
using Synex.Core.GameDefinitions;

namespace Synex.Server.Definitions;

/// <summary>
/// The publisher's signing tool, run on the maintainer's own computer:
/// <c>definitions keygen &lt;privateKey.pem&gt; &lt;publicKey.pem&gt;</c> and
/// <c>definitions sign &lt;privateKey.pem&gt; &lt;inputDir&gt; &lt;outputDir&gt;</c>.
/// Relative paths start at the server project folder under <c>dotnet run</c>.
/// </summary>
public static class DefinitionsCli
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Returns the process exit code.</summary>
    public static int Run(string[] args, TextWriter output)
    {
        try
        {
            switch (args)
            {
                case ["keygen", var privatePath, var publicPath]:
                    GenerateKeys(privatePath, publicPath);
                    output.WriteLine("Keys written. Keep the private key offline and out of git.");
                    return 0;

                case ["sign", var privatePath, var inputDirectory, var outputDirectory]:
                    Sign(privatePath, inputDirectory, outputDirectory, output);
                    return 0;

                default:
                    output.WriteLine("Usage: definitions keygen <private.pem> <public.pem>");
                    output.WriteLine("       definitions sign <private.pem> <inputDir> <outputDir>");
                    return 2;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException
            or ArgumentException or GameDefinitionValidationException)
        {
            output.WriteLine($"Failed: {ex.Message}");
            return 1;
        }
    }

    private static void GenerateKeys(string privatePath, string publicPath)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        // CreateNew: overwriting a key would orphan every installed client.
        using (var writer = new StreamWriter(privatePath, options))
        {
            writer.Write(key.ExportPkcs8PrivateKeyPem());
        }

        File.WriteAllText(publicPath, key.ExportSubjectPublicKeyInfoPem());
    }

    private static void Sign(string privatePath, string inputDirectory, string outputDirectory, TextWriter output)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(privatePath));

        // Sign everything before writing, so one bad definition publishes nothing.
        var signed = Directory.EnumerateFiles(inputDirectory, "*.json")
            .Order(StringComparer.Ordinal)
            .Select(path => DefinitionSignature.Sign(File.ReadAllText(path), key))
            .ToList();

        Directory.CreateDirectory(outputDirectory);

        foreach (var definition in signed)
        {
            var path = Path.Combine(outputDirectory, definition.GameId + DefinitionStore.FileSuffix);
            File.WriteAllText(path, JsonSerializer.Serialize(definition, JsonOptions));
            output.WriteLine($"Signed {definition.GameId} version {definition.DefinitionVersion}.");
        }
    }
}
