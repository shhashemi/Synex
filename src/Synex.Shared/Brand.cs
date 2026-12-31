namespace Synex.Shared;

/// <summary>The product name, always written in Latin letters.</summary>
public static class Brand
{
    public const string Name = "Synex";

    /// <summary>
    /// For use inside Persian plain text: an explicit left-to-right embedding
    /// (U+202A ... U+202C) keeps the neighbouring punctuation and spaces in
    /// place. Embeddings are used rather than isolates because older text
    /// stacks, WPF included, do not handle U+2066. Titles that hold only the
    /// name use <see cref="Name"/>. In HTML use &lt;bdi&gt; instead.
    /// </summary>
    public const string InText = "\u202A" + Name + "\u202C";
}
