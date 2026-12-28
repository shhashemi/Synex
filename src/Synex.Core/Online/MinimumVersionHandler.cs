using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Synex.Shared.Updates;

namespace Synex.Core.Online;

/// <summary>
/// Keeps a client older than the server's minimum version offline: API calls
/// are answered locally with 426 until it updates. The update feed itself is
/// downloaded by Velopack and does not pass through here. An unreachable or
/// unreadable policy blocks nothing.
/// </summary>
public sealed class MinimumVersionHandler(Uri policyUri, Version currentVersion, TimeProvider time) : DelegatingHandler
{
    private static readonly TimeSpan SuccessLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(1);

    private DateTimeOffset _nextCheck = DateTimeOffset.MinValue;

    public bool UpdateRequired { get; private set; }

    /// <summary>Raised when <see cref="UpdateRequired"/> changes; possibly off the UI thread.</summary>
    public event EventHandler? Changed;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri != policyUri)
        {
            if (time.GetUtcNow() >= _nextCheck)
            {
                await CheckAsync(cancellationToken);
            }

            if (UpdateRequired)
            {
                return new HttpResponseMessage(HttpStatusCode.UpgradeRequired) { RequestMessage = request };
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        ClientVersionPolicy? policy = null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, policyUri);
            using var response = await base.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                policy = await response.Content.ReadFromJsonAsync<ClientVersionPolicy>(cancellationToken);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException or IOException)
        {
            // Retried soon; the last known answer stays.
        }

        if (policy is null || !ClientVersion.TryParse(policy.MinimumVersion, out var minimum))
        {
            _nextCheck = time.GetUtcNow() + FailureLifetime;
            return;
        }

        _nextCheck = time.GetUtcNow() + SuccessLifetime;
        var required = currentVersion < minimum;
        if (required != UpdateRequired)
        {
            UpdateRequired = required;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
