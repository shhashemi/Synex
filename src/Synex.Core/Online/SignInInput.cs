using System.Globalization;
using System.Text;

namespace Synex.Core.Online;

/// <summary>Cleans what the user typed on the sign-in screen; a Persian keyboard is normal here.</summary>
public static class SignInInput
{
    private const int CodeLength = 6;

    /// <summary>Returns the trimmed address without direction marks, or null if it is clearly not one.</summary>
    public static string? NormalizeEmail(string? text)
    {
        var email = Clean(text);
        var at = email.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at < email.Length - 1 && !email.Any(char.IsWhiteSpace) ? email : null;
    }

    /// <summary>Returns the six ASCII digits of an emailed code, or null.</summary>
    public static string? NormalizeCode(string? text)
    {
        var code = new StringBuilder();
        foreach (var c in Clean(text))
        {
            if (char.IsDigit(c))
            {
                // Covers Latin, Persian and Arabic digits.
                code.Append((int)char.GetNumericValue(c));
            }
            else if (!char.IsWhiteSpace(c))
            {
                return null;
            }
        }

        return code.Length == CodeLength ? code.ToString() : null;
    }

    // Text pasted from right-to-left apps often carries invisible format characters.
    private static string Clean(string? text) =>
        string.Concat((text ?? string.Empty).Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.Format)).Trim();
}
