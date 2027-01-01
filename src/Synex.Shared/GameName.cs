namespace Synex.Shared;

/// <summary>Game names are always English; this keeps them in order inside Persian text.</summary>
public static class GameName
{
    /// <summary>
    /// Wraps a Latin name in a left-to-right embedding (as <see cref="Brand.InText"/> does),
    /// so its digits and the neighbouring punctuation stay in place. Other text is returned as is.
    /// </summary>
    public static string InText(string name) =>
        name.All(char.IsAscii) ? "\u202A" + name + "\u202C" : name;
}
