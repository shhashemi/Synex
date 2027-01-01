using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Synex.Shared;

namespace Synex.Core.Online;

public enum GoogleSignInError
{
    None,
    Failed,
    TimedOut,
    Offline,
}

/// <summary><see cref="IdToken"/> is set exactly when <see cref="Error"/> is None.</summary>
public sealed record GoogleSignInResult(GoogleSignInError Error, string? IdToken = null);

/// <summary>
/// Google sign-in for a desktop app: the system browser, a one-time listener on
/// 127.0.0.1 and PKCE. The result is an ID token for the Synex server.
/// VERIFY: not yet tried against Google.
/// </summary>
public sealed class GoogleSignInFlow(
    HttpClient http, string? clientId, string? clientSecret, TimeSpan? timeout = null)
{
    private const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const int MaxRequestBytes = 16 * 1024;

    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(5);

    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromMinutes(5);

    /// <summary>False until an OAuth client of type "Desktop app" is configured.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret);

    /// <summary>Waits for the user to finish in the browser; cancelling throws.</summary>
    public async Task<GoogleSignInResult> RunAsync(
        Action<Uri> openBrowser, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return new GoogleSignInResult(GoogleSignInError.Failed);
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_timeout);

        var listener = new TcpListener(IPAddress.Loopback, 0);
        try
        {
            listener.Start();
            var redirect = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/";
            var state = RandomText();
            var verifier = RandomText();

            openBrowser(BuildAuthorizationUri(redirect, state, verifier));

            var code = await WaitForCodeAsync(listener, state, limit.Token);
            return code is null
                ? new GoogleSignInResult(GoogleSignInError.Failed)
                : await ExchangeAsync(code, redirect, verifier, limit.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new GoogleSignInResult(GoogleSignInError.TimedOut);
        }
        catch (HttpRequestException)
        {
            return new GoogleSignInResult(GoogleSignInError.Offline);
        }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException
            or System.ComponentModel.Win32Exception or JsonException)
        {
            // No browser, no free port, or an unreadable answer.
            return new GoogleSignInResult(GoogleSignInError.Failed);
        }
        finally
        {
            listener.Stop();
        }
    }

    private Uri BuildAuthorizationUri(string redirect, string state, string verifier)
    {
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var parameters = new Dictionary<string, string>
        {
            ["client_id"] = clientId!,
            ["redirect_uri"] = redirect,
            ["response_type"] = "code",
            ["scope"] = "openid email",
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["prompt"] = "select_account",
        };
        var query = string.Join('&', parameters.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return new Uri($"{AuthorizationEndpoint}?{query}");
    }

    /// <summary>Returns the code, or null if the user refused.</summary>
    private static async Task<string?> WaitForCodeAsync(
        TcpListener listener, string state, CancellationToken cancellationToken)
    {
        while (true)
        {
            using var client = await listener.AcceptTcpClientAsync(cancellationToken);

            // Browsers also open idle connections; those must not block the real one.
            using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            connection.CancelAfter(ConnectionTimeout);
            try
            {
                var stream = client.GetStream();
                var query = ParseQuery(await ReadRequestAsync(stream, connection.Token));

                // Anything without our state (favicon, another program) is ignored.
                var ours = query.GetValueOrDefault("state") == state;
                var code = ours ? query.GetValueOrDefault("code") : null;
                await ReplyAsync(stream, ours, code is not null, connection.Token);
                if (ours)
                {
                    return code;
                }
            }
            catch (IOException)
            {
                // The browser closed this connection; wait for the next one.
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // An idle connection.
            }
        }
    }

    // Reads all headers: closing with unread data would reset the connection.
    private static async Task<string> ReadRequestAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxRequestBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), cancellationToken);
            if (read == 0)
            {
                break;
            }

            length += read;
            if (buffer.AsSpan(0, length).IndexOf("\r\n\r\n"u8) >= 0)
            {
                break;
            }
        }

        return Encoding.ASCII.GetString(buffer, 0, length);
    }

    // The first line looks like "GET /?state=...&code=... HTTP/1.1".
    private static Dictionary<string, string> ParseQuery(string request)
    {
        var parts = request.Split('\r', 2)[0].Split(' ');
        var start = parts.Length == 3 ? parts[1].IndexOf('?', StringComparison.Ordinal) : -1;
        var values = new Dictionary<string, string>();
        if (start < 0)
        {
            return values;
        }

        foreach (var pair in parts[1][(start + 1)..].Split('&'))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0)
            {
                values[pair[..separator]] = Uri.UnescapeDataString(pair[(separator + 1)..]);
            }
        }

        return values;
    }

    private static async Task ReplyAsync(
        Stream stream, bool ours, bool succeeded, CancellationToken cancellationToken)
    {
        var text = succeeded
            ? $"ورود انجام شد. به برنامه‌ی {Brand.InText} برگردید."
            : $"ورود انجام نشد. به برنامه‌ی {Brand.InText} برگردید.";
        var body = Encoding.UTF8.GetBytes(ResultPage(text, succeeded));
        var status = ours ? "200 OK" : "404 Not Found";
        var head = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");

        await stream.WriteAsync(head, cancellationToken);
        await stream.WriteAsync(body, cancellationToken);
    }

    // Self-contained: the listener serves this one response and no other files.
    // Colours follow docs/DESIGN.md.
    private static string ResultPage(string text, bool succeeded)
    {
        var mark = succeeded ? "&#10003;" : "!";
        var color = succeeded ? "#36D69A" : "#FF7A59";
        return $$"""
            <!doctype html>
            <html lang="fa" dir="rtl">
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Brand.InText}}</title>
            <style>
            body { margin: 0; min-height: 100vh; display: grid; place-items: center; color: #F5F5F7;
              background: radial-gradient(40rem 24rem at 80% 0, rgba(229,29,59,.18), transparent 70%) #09090D;
              font: 1.1rem/1.9 Vazirmatn, Vazir, "Segoe UI", Tahoma, sans-serif; }
            main { box-sizing: border-box; width: min(26rem, 100% - 2rem); padding: 2.5rem 1.5rem; text-align: center;
              background: #1B1A22; border: 1px solid rgba(229,29,59,.45); border-radius: 16px;
              box-shadow: 0 0 40px rgba(229,29,59,.16); }
            span { display: inline-grid; place-items: center; width: 4rem; height: 4rem; border-radius: 50%;
              border: 2px solid {{color}}; color: {{color}}; font-size: 2rem; font-weight: 700; }
            p { margin: 1.25rem 0 0; }
            </style>
            <main><span aria-hidden="true">{{mark}}</span><p>{{text}}</p></main>
            </html>
            """;
    }

    private async Task<GoogleSignInResult> ExchangeAsync(
        string code, string redirect, string verifier, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = clientId!,
            ["client_secret"] = clientSecret!,
            ["redirect_uri"] = redirect,
            ["code_verifier"] = verifier,
        });
        using var response = await http.PostAsync(new Uri(TokenEndpoint), content, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return new GoogleSignInResult(GoogleSignInError.Failed);
        }

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return json.RootElement.ValueKind == JsonValueKind.Object
            && json.RootElement.TryGetProperty("id_token", out var token)
            && token.ValueKind == JsonValueKind.String
                ? new GoogleSignInResult(GoogleSignInError.None, token.GetString())
                : new GoogleSignInResult(GoogleSignInError.Failed);
    }

    private static string RandomText() => Base64Url(RandomNumberGenerator.GetBytes(32));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
