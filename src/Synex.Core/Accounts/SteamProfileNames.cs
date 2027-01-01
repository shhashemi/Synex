using System.Net;
using System.Xml;
using System.Xml.Linq;

namespace Synex.Core.Accounts;

/// <summary>
/// Looks up persona names on public Steam profile pages, for accounts the local
/// files do not know. Sends a SteamID64 to Steam, so nothing is requested unless
/// <c>isAllowed</c> says the user agreed. One request at a time, spaced out.
/// Failures return null; names and ids are never logged.
/// VERIFY: <c>?xml=1</c> answers with <c>profile/steamID</c> holding the persona
/// name, or <c>response/error</c> for an unknown id.
/// </summary>
public sealed class SteamProfileNames(
    HttpClient http,
    AccountNameCache cache,
    Func<bool> isAllowed,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task>? delay = null)
{
    public const int Attempts = 3;
    private const int MaxResponseBytes = 1024 * 1024;

    public static readonly TimeSpan RequestSpacing = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(5);

    private readonly Func<TimeSpan, CancellationToken, Task> _delay =
        delay ?? ((wait, token) => Task.Delay(wait, time, token));

    private readonly SemaphoreSlim _turn = new(1, 1);
    private DateTimeOffset _lastRequest = DateTimeOffset.MinValue;

    /// <summary>The persona name, or null if not allowed, unknown or unreachable.</summary>
    public async Task<string?> GetAsync(string steamId64, CancellationToken cancellationToken = default)
    {
        // Digits only: the value becomes part of the address.
        if (!ulong.TryParse(steamId64, out var id) || !isAllowed())
        {
            return null;
        }

        var key = "steam:" + id;
        await _turn.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (cache.TryGet(key, out var cached))
            {
                return cached;
            }

            var address = new Uri($"https://steamcommunity.com/profiles/{id}?xml=1");
            for (var attempt = 1; attempt <= Attempts; attempt++)
            {
                if (attempt > 1)
                {
                    // 2 s, then 4 s.
                    await _delay(TimeSpan.FromSeconds(1 << (attempt - 1)), cancellationToken).ConfigureAwait(false);
                }

                await WaitForSpacingAsync(cancellationToken).ConfigureAwait(false);

                // The setting can be switched off while waiting.
                if (!isAllowed())
                {
                    return null;
                }

                var (retry, answered, name) = await TryOnceAsync(address, cancellationToken).ConfigureAwait(false);
                if (answered)
                {
                    cache.Set(key, name);
                    return name;
                }

                if (!retry)
                {
                    break;
                }
            }

            return null;
        }
        finally
        {
            _turn.Release();
        }
    }

    private async Task WaitForSpacingAsync(CancellationToken cancellationToken)
    {
        var wait = _lastRequest == DateTimeOffset.MinValue
            ? TimeSpan.Zero
            : _lastRequest + RequestSpacing - time.GetUtcNow();

        if (wait > TimeSpan.Zero)
        {
            await _delay(wait, cancellationToken).ConfigureAwait(false);
        }

        _lastRequest = time.GetUtcNow();
    }

    // "Answered" means Steam gave a definite result that may be cached.
    private async Task<(bool Retry, bool Answered, string? Name)> TryOnceAsync(
        Uri address, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(AttemptTimeout);

        try
        {
            using var response = await http.GetAsync(address, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var transient = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
                    || (int)response.StatusCode >= 500;
                return (transient, false, null);
            }

            var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            if (body.Length > MaxResponseBytes)
            {
                return (false, false, null);
            }

            // XDocument.Parse rejects DTDs, so there are no external entities.
            var root = XDocument.Parse(body).Root;
            if (root?.Name.LocalName == "profile")
            {
                var name = root.Element("steamID")?.Value.Trim();
                return (false, true, string.IsNullOrEmpty(name) ? null : name);
            }

            return (false, root?.Element("error") is not null, null);
        }
        catch (HttpRequestException)
        {
            return (true, false, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (true, false, null);
        }
        catch (XmlException)
        {
            // Not the expected page; asking again would not help.
            return (false, false, null);
        }
    }
}
