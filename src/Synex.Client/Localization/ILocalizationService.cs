using System.Globalization;
using System.Windows;

namespace Synex.Client.Localization;

/// <summary>
/// Looks up user-facing strings and exposes the app's current UI culture.
/// Persian is the only supported language today, but every string goes
/// through this service (instead of being written as a literal in XAML or
/// code) so a real language switch (see the Phase E "language placeholder"
/// setting) only means adding another dictionary here.
/// </summary>
public interface ILocalizationService
{
    /// <summary>The UI culture currently in effect (fa-IR today).</summary>
    CultureInfo CurrentCulture { get; }

    /// <summary>The reading direction for <see cref="CurrentCulture"/>, applied app-wide.</summary>
    FlowDirection FlowDirection { get; }

    /// <summary>
    /// Returns the localized string for <paramref name="key"/>, or the key
    /// itself (so a missing translation is visible instead of crashing).
    /// </summary>
    string GetString(string key);
}
