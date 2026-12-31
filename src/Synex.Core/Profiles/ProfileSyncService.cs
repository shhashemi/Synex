using System.Text.Json;
using Synex.Core.Online;
using Synex.Shared.Profiles;

namespace Synex.Core.Profiles;

/// <summary>What a sync call did to one profile, for a status line in a future UI (G4+).</summary>
public enum ProfileSyncOutcome
{
    /// <summary>First sync of a profile that existed only locally.</summary>
    UploadedNew,

    /// <summary>First sync of a profile that existed only on the server.</summary>
    DownloadedNew,

    /// <summary>Only the local copy had changed since the last sync.</summary>
    UploadedUpdate,

    /// <summary>Only the server copy had changed since the last sync.</summary>
    DownloadedUpdate,

    /// <summary>Both sides changed; the newer one (by <see cref="GameProfile.UpdatedAtUtc"/>) won and overwrote the other.</summary>
    ConflictKeptLocal,
    ConflictKeptRemote,

    /// <summary>Neither side had changed since the last sync.</summary>
    Unchanged,

    /// <summary>Linked but the server record is gone; left untouched rather than guessing which side is right.</summary>
    RemoteDeleted,

    Failed,
}

/// <summary><paramref name="Error"/> says why a server call failed, when one did.</summary>
public sealed record ProfileSyncResult(string LocalId, string Name, ProfileSyncOutcome Outcome, ApiError Error = ApiError.None);

public sealed record ProfileSyncReport(IReadOnlyList<ProfileSyncResult> Results)
{
    public bool HasFailures => Results.Any(r => r.Outcome == ProfileSyncOutcome.Failed);
}

/// <summary>
/// Brings the local profile library (B9 <see cref="ProfileRepository"/>)
/// and the signed-in user's server profiles (F4) into agreement.
///
/// Conflict rule: a profile is "changed" on a side when that side's
/// timestamp is newer than the one recorded at the last successful sync
/// (<see cref="SyncLink"/>). If only one side changed, the other is
/// overwritten with it. If both changed, the one with the newer
/// <see cref="GameProfile.UpdatedAtUtc"/> / <see cref="ProfileSummary.UpdatedAtUtc"/>
/// wins outright (last-write-wins; ties favor the server). A local
/// profile is never recreated after the user deletes its file: once a
/// link exists, a missing local file is left alone rather than
/// re-downloaded, and a missing server record is reported as
/// <see cref="ProfileSyncOutcome.RemoteDeleted"/> rather than re-uploaded
/// or deleted locally.
/// </summary>
public sealed class ProfileSyncService(ProfileRepository repository, SynexApiClient apiClient, SyncLinkStore linkStore)
{
    public async Task<ProfileSyncReport> SyncAsync(CancellationToken cancellationToken = default)
    {
        var remoteList = await apiClient.GetAsync<List<ProfileSummary>>("api/profiles", cancellationToken);
        if (!remoteList.IsSuccess || remoteList.Value is null)
        {
            return new ProfileSyncReport([new ProfileSyncResult("-", "-", ProfileSyncOutcome.Failed)]);
        }

        var remoteSummaries = remoteList.Value.ToDictionary(summary => summary.Id);
        var links = linkStore.Load();

        // Remote ids this device has ever linked to a local profile: a
        // local deletion must never cause an automatic re-download below.
        var linkedRemoteIds = links.Values.Select(link => link.RemoteId).ToHashSet();

        var results = new List<ProfileSyncResult>();

        foreach (var local in repository.List())
        {
            results.Add(await SyncOneAsync(local, remoteSummaries, links, cancellationToken));
        }

        foreach (var remote in remoteSummaries.Values)
        {
            if (!linkedRemoteIds.Contains(remote.Id))
            {
                results.Add(await DownloadNewAsync(remote, links, cancellationToken));
            }
        }

        linkStore.Save(links);
        return new ProfileSyncReport(results);
    }

    /// <summary>
    /// Brings one profile up to date on the server, under the same conflict rule
    /// as <see cref="SyncAsync"/>, and returns its server id. Because the user
    /// asked for this profile to be online, a deleted server record is recreated.
    /// </summary>
    public async Task<ApiResult<Guid>> PushAsync(GameProfile local, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(local);

        var remoteList = await apiClient.GetAsync<List<ProfileSummary>>("api/profiles", cancellationToken);
        if (!remoteList.IsSuccess || remoteList.Value is null)
        {
            return new ApiResult<Guid>(remoteList.Error);
        }

        var remoteSummaries = remoteList.Value.ToDictionary(summary => summary.Id);
        var links = linkStore.Load();
        if (links.TryGetValue(local.Id, out var link) && !remoteSummaries.ContainsKey(link.RemoteId))
        {
            links.Remove(local.Id);
        }

        var result = await SyncOneAsync(local, remoteSummaries, links, cancellationToken);
        if (result.Outcome == ProfileSyncOutcome.Failed)
        {
            return new ApiResult<Guid>(result.Error == ApiError.None ? ApiError.ServerError : result.Error);
        }

        linkStore.Save(links);
        return new ApiResult<Guid>(ApiError.None, links[local.Id].RemoteId);
    }

    private async Task<ProfileSyncResult> SyncOneAsync(
        GameProfile local,
        Dictionary<Guid, ProfileSummary> remoteSummaries,
        Dictionary<string, SyncLink> links,
        CancellationToken cancellationToken)
    {
        if (!links.TryGetValue(local.Id, out var link))
        {
            return await UploadAsync(local, null, links, ProfileSyncOutcome.UploadedNew, cancellationToken);
        }

        if (!remoteSummaries.TryGetValue(link.RemoteId, out var remote))
        {
            return new ProfileSyncResult(local.Id, local.Name, ProfileSyncOutcome.RemoteDeleted);
        }

        var localChanged = local.UpdatedAtUtc > link.LastSyncedLocalUpdatedAtUtc;
        var remoteChanged = remote.UpdatedAtUtc > link.LastSyncedRemoteUpdatedAtUtc;

        if (!localChanged && !remoteChanged)
        {
            return new ProfileSyncResult(local.Id, local.Name, ProfileSyncOutcome.Unchanged);
        }

        if (localChanged && remoteChanged)
        {
            return local.UpdatedAtUtc >= remote.UpdatedAtUtc
                ? await UploadAsync(local, link, links, ProfileSyncOutcome.ConflictKeptLocal, cancellationToken)
                : await DownloadAsync(remote, links, ProfileSyncOutcome.ConflictKeptRemote, cancellationToken);
        }

        return localChanged
            ? await UploadAsync(local, link, links, ProfileSyncOutcome.UploadedUpdate, cancellationToken)
            : await DownloadAsync(remote, links, ProfileSyncOutcome.DownloadedUpdate, cancellationToken);
    }

    /// <summary><paramref name="link"/> is null exactly for a profile never synced before (create instead of update).</summary>
    private async Task<ProfileSyncResult> UploadAsync(
        GameProfile local, SyncLink? link, Dictionary<string, SyncLink> links, ProfileSyncOutcome outcome, CancellationToken cancellationToken)
    {
        var request = new ProfileUploadRequest(local.GameId, local.Name, ProfileStorage.Serialize(local));

        var response = link is null
            ? await apiClient.PostAsync<ProfileSummary>("api/profiles", request, cancellationToken)
            : await apiClient.PutAsync<ProfileSummary>($"api/profiles/{link.RemoteId}", request, cancellationToken);

        if (!response.IsSuccess || response.Value is null)
        {
            return new ProfileSyncResult(local.Id, local.Name, ProfileSyncOutcome.Failed, response.Error);
        }

        links[local.Id] = new SyncLink(response.Value.Id, local.UpdatedAtUtc, response.Value.UpdatedAtUtc);
        return new ProfileSyncResult(local.Id, local.Name, outcome);
    }

    private async Task<ProfileSyncResult> DownloadAsync(
        ProfileSummary remote, Dictionary<string, SyncLink> links, ProfileSyncOutcome outcome, CancellationToken cancellationToken)
    {
        var detail = await apiClient.GetAsync<ProfileDetail>($"api/profiles/{remote.Id}", cancellationToken);
        if (!detail.IsSuccess || detail.Value is null)
        {
            return new ProfileSyncResult(remote.Id.ToString(), remote.Name, ProfileSyncOutcome.Failed, detail.Error);
        }

        GameProfile downloaded;
        try
        {
            downloaded = ProfileStorage.Deserialize(detail.Value.Content);
        }
        catch (JsonException)
        {
            return new ProfileSyncResult(remote.Id.ToString(), remote.Name, ProfileSyncOutcome.Failed);
        }

        repository.Save(downloaded);
        links[downloaded.Id] = new SyncLink(remote.Id, downloaded.UpdatedAtUtc, remote.UpdatedAtUtc);
        return new ProfileSyncResult(downloaded.Id, downloaded.Name, outcome);
    }

    private Task<ProfileSyncResult> DownloadNewAsync(
        ProfileSummary remote, Dictionary<string, SyncLink> links, CancellationToken cancellationToken) =>
        DownloadAsync(remote, links, ProfileSyncOutcome.DownloadedNew, cancellationToken);
}
