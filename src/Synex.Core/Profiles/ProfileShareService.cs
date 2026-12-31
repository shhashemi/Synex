using System.Text.Json;
using Synex.Core.Online;
using Synex.Shared.GameDefinitions;
using Synex.Shared.Profiles;

namespace Synex.Core.Profiles;

/// <summary>
/// The client side of share codes (F5): creates, lists and revokes codes for a
/// local profile, and imports the profile behind someone's code.
/// Failures come back as <see cref="ApiError"/>. <see cref="ApiError.InvalidRequest"/>
/// usually means the account's profile cap was reached.
/// </summary>
public sealed class ProfileShareService(
    ProfileRepository repository,
    ProfileSyncService sync,
    SynexApiClient apiClient,
    SyncLinkStore linkStore)
{
    /// <summary>
    /// Uploads the profile, with private settings removed, and creates a code
    /// for it. If privacy cleanup or sync changes the profile, the local copy is
    /// updated too, so reload the library afterwards.
    /// </summary>
    public async Task<ApiResult<ShareCodeSummary>> CreateAsync(
        GameDefinition definition, GameProfile profile, CancellationToken cancellationToken = default)
    {
        var clean = SaveScrubbed(definition, profile);

        var pushed = await sync.PushAsync(clean, cancellationToken);
        if (!pushed.IsSuccess)
        {
            return new ApiResult<ShareCodeSummary>(pushed.Error);
        }

        // The sync may have downloaded a newer server copy, which needs the same cleanup.
        var current = repository.List().FirstOrDefault(p => p.Id == clean.Id) ?? clean;
        var cleaned = SaveScrubbed(definition, current);
        if (!ReferenceEquals(cleaned, current))
        {
            pushed = await sync.PushAsync(cleaned, cancellationToken);
            if (!pushed.IsSuccess)
            {
                return new ApiResult<ShareCodeSummary>(pushed.Error);
            }
        }

        return await apiClient.PostAsync<ShareCodeSummary>(
            "api/share", new ShareCodeCreateRequest(pushed.Value, null), cancellationToken);
    }

    /// <summary>The active codes of a local profile; empty for one that was never uploaded.</summary>
    public async Task<ApiResult<IReadOnlyList<ShareCodeSummary>>> ListAsync(
        string profileId, CancellationToken cancellationToken = default)
    {
        if (!linkStore.Load().TryGetValue(profileId, out var link))
        {
            return new ApiResult<IReadOnlyList<ShareCodeSummary>>(ApiError.None, []);
        }

        var response = await apiClient.GetAsync<List<ShareCodeSummary>>(
            $"api/share/profile/{link.RemoteId}", cancellationToken);
        return new ApiResult<IReadOnlyList<ShareCodeSummary>>(response.Error, response.Value);
    }

    public Task<ApiResult> RevokeAsync(Guid shareId, CancellationToken cancellationToken = default) =>
        apiClient.DeleteAsync($"api/share/{shareId}", cancellationToken);

    /// <summary>
    /// Redeems a code (already normalized to six ASCII digits) and saves the
    /// shared profile in the local library under a new id, so it can never
    /// overwrite an existing one.
    /// </summary>
    public async Task<ApiResult<GameProfile>> ImportAsync(
        string code,
        IReadOnlyCollection<GameDefinition> definitions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        var redeemed = await apiClient.PostAsync<ProfileSummary>(
            "api/share/redeem", new ShareCodeRedeemRequest(code), cancellationToken);
        if (!redeemed.IsSuccess || redeemed.Value is null)
        {
            return new ApiResult<GameProfile>(redeemed.Error);
        }

        var remoteId = redeemed.Value.Id;
        var detail = await apiClient.GetAsync<ProfileDetail>($"api/profiles/{remoteId}", cancellationToken);
        if (!detail.IsSuccess || detail.Value is null)
        {
            return new ApiResult<GameProfile>(detail.Error);
        }

        GameProfile imported;
        try
        {
            var shared = ProfileStorage.Deserialize(detail.Value.Content);
            var definition = definitions.FirstOrDefault(d => d.GameId == shared.GameId);
            if (definition is null)
            {
                return new ApiResult<GameProfile>(ApiError.ServerError);
            }

            var now = DateTimeOffset.UtcNow;
            var renewed = GameProfile.Create(
                Guid.NewGuid().ToString(), shared.GameId, shared.Name, now, shared.Documents);
            imported = ProfilePrivacy.Scrub(definition, renewed, now);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or FormatException)
        {
            return new ApiResult<GameProfile>(ApiError.ServerError);
        }

        repository.Save(imported);

        // Store the new id on the server as well, so other devices see the same profile.
        var updated = await apiClient.PutAsync<ProfileSummary>(
            $"api/profiles/{remoteId}",
            new ProfileUploadRequest(imported.GameId, imported.Name, ProfileStorage.Serialize(imported)),
            cancellationToken);

        // If that upload failed, the old local timestamp makes the next sync retry it.
        var links = linkStore.Load();
        links[imported.Id] = updated.IsSuccess && updated.Value is not null
            ? new SyncLink(remoteId, imported.UpdatedAtUtc, updated.Value.UpdatedAtUtc)
            : new SyncLink(remoteId, DateTimeOffset.MinValue, detail.Value.UpdatedAtUtc);
        linkStore.Save(links);

        return new ApiResult<GameProfile>(ApiError.None, imported);
    }

    private GameProfile SaveScrubbed(GameDefinition definition, GameProfile profile)
    {
        var clean = ProfilePrivacy.Scrub(definition, profile, DateTimeOffset.UtcNow);
        if (!ReferenceEquals(clean, profile))
        {
            repository.Save(clean);
        }

        return clean;
    }
}
