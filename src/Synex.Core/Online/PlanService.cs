using Synex.Shared.Plans;

namespace Synex.Core.Online;

/// <summary>
/// The signed-in user's plan, cached briefly. Null when signed out or the
/// server cannot be reached; no plan limits apply then.
/// </summary>
public sealed class PlanService
{
    private static readonly TimeSpan SuccessLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly SynexApiClient _api;
    private readonly TimeProvider _time;
    private EntitlementsResponse? _plan;
    private DateTimeOffset _validUntil = DateTimeOffset.MinValue;
    private int _session;

    public PlanService(SynexApiClient api, TimeProvider time)
    {
        _api = api;
        _time = time;
        api.SessionChanged += (_, _) =>
        {
            _session++;
            _validUntil = DateTimeOffset.MinValue;
        };
    }

    public async Task<EntitlementsResponse?> GetAsync(bool refresh = false)
    {
        if (!await _api.IsSignedInAsync())
        {
            return null;
        }

        if (!refresh && _time.GetUtcNow() < _validUntil)
        {
            return _plan;
        }

        var session = _session;
        EntitlementsResponse? plan = null;
        try
        {
            using var timeout = new CancellationTokenSource(Patience);
            plan = (await _api.GetAsync<EntitlementsResponse>("api/entitlements", timeout.Token)).Value;
        }
        catch (OperationCanceledException)
        {
            // A slow server counts as unreachable.
        }

        // An answer for an account that has since signed out is not kept.
        if (session == _session)
        {
            _plan = plan;
            _validUntil = _time.GetUtcNow() + (plan is null ? FailureLifetime : SuccessLifetime);
        }

        return plan;
    }
}
