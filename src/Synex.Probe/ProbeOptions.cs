namespace Synex.Probe;

/// <summary>Command-line overrides for folders that detection gets wrong.</summary>
public sealed record ProbeOptions(string? SteamPath, string? Cs2Path, string? R6Path)
{
    public const string Usage =
        "Usage: Synex.Probe [--steam-path <main Steam folder>] [--cs2-path <CS2 install folder>] [--r6-path <R6 install folder>]";

    /// <summary>Parses the arguments; returns null if they are invalid.</summary>
    public static ProbeOptions? Parse(IReadOnlyList<string> args)
    {
        var options = new ProbeOptions(null, null, null);

        for (var i = 0; i < args.Count; i += 2)
        {
            if (i + 1 >= args.Count || string.IsNullOrWhiteSpace(args[i + 1]))
            {
                return null;
            }

            var value = args[i + 1];

            switch (args[i])
            {
                case "--steam-path":
                    options = options with { SteamPath = value };
                    break;
                case "--cs2-path":
                    options = options with { Cs2Path = value };
                    break;
                case "--r6-path":
                    options = options with { R6Path = value };
                    break;
                default:
                    return null;
            }
        }

        return options;
    }
}
