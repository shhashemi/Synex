namespace Synex.Shared;

/// <summary>The product name, always written in Latin letters.</summary>
public static class Brand
{
    public const string Name = "Synex";

    /// <summary>
    /// For use inside Persian plain text: an explicit left-to-right embedding
    /// keeps neighbouring punctuation and spaces in place. Titles that hold
    /// only the name use <see cref="Name"/>; in HTML use &lt;bdi lang="en"&gt;.
    /// </summary>
    public const string InText = "\u202A" + Name + "\u202C";
}
