using System.Text;
using Synex.Core.Settings.Catalog;

namespace Synex.Core.Settings.Viewing;

/// <summary>Category and text filtering for the settings viewer.</summary>
public static class SettingsSearch
{
    /// <summary>
    /// Keeps entries of <paramref name="category"/> (null means all) whose
    /// label, key path or value contains every word of <paramref name="query"/>.
    /// </summary>
    public static IEnumerable<ClassifiedSettingEntry> Filter(
        IEnumerable<ClassifiedSettingEntry> entries,
        SettingCategory? category,
        string? query)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var words = Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return entries.Where(entry =>
        {
            if (category is not null && entry.Category != category)
            {
                return false;
            }

            if (words.Length == 0)
            {
                return true;
            }

            var haystack = Normalize($"{entry.Label} {entry.Entry.Path} {entry.Entry.RawValue}");
            return words.All(word => haystack.Contains(word, StringComparison.Ordinal));
        });
    }

    /// <summary>Unifies Arabic/Persian letter forms and digits, drops the zero-width non-joiner, lowercases.</summary>
    private static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var result = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            var mapped = c switch
            {
                '\u064A' => '\u06CC', // Arabic yeh
                '\u0643' => '\u06A9', // Arabic kaf
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                _ => char.ToLowerInvariant(c),
            };

            if (mapped != '\u200C')
            {
                result.Append(mapped);
            }
        }

        return result.ToString();
    }
}
