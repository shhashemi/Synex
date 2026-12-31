using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Synex.Client.Themes;

/// <summary>
/// Resolves the app's Persian font family, falling back to Windows-shipped
/// fonts when the bundled font file is not present. The font itself
/// (Assets/Fonts/Vazir-Regular.ttf, plus the Medium/Bold weights in the
/// same folder) ships with the repo — see Assets/Fonts/LICENSE.txt — but
/// this must still never assume the file exists, for builds taken before
/// that commit.
/// </summary>
public static class FontLoader
{
    private const string FontFileResourcePath = "Assets/Fonts/Vazir-Regular.ttf";
    private const string PackFamilyReference = "./Assets/Fonts/#Vazir";

    /// <summary>
    /// Fonts installed with Windows that render Persian text reasonably;
    /// used until the bundled font is added, and as a last resort after it.
    /// </summary>
    private static readonly FontFamily FallbackFamily = new("Segoe UI, Tahoma");

    /// <summary>
    /// Returns the bundled font if it was embedded as a WPF resource at
    /// build time, otherwise <see cref="FallbackFamily"/>. Safe to call
    /// before any font file exists on disk.
    /// </summary>
    public static FontFamily ResolveAppFontFamily()
    {
        return IsFontResourceEmbedded() ? BuildPackFontFamily() : FallbackFamily;
    }

    private static bool IsFontResourceEmbedded()
    {
        try
        {
            var probeUri = new Uri(FontFileResourcePath, UriKind.Relative);
            using var stream = Application.GetResourceStream(probeUri)?.Stream;
            return stream is not null;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static FontFamily BuildPackFontFamily() =>
        new(new Uri("pack://application:,,,/"), PackFamilyReference);
}
