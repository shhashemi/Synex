using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Synex.Shared.Profiles;

namespace Synex.Server.Profiles;

/// <summary>Registration and routes of the profiles API (F4), all behind a signed-in <see cref="ClaimsPrincipal"/> (F3).</summary>
public static class ProfilesApi
{
    public static IServiceCollection AddProfilesApi(this IServiceCollection services) =>
        services.AddScoped<ProfilesService>();

    public static void MapProfilesApi(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/profiles").RequireAuthorization();

        group.MapGet("/", async (ProfilesService profiles, ClaimsPrincipal user, CancellationToken cancellationToken) =>
            Results.Ok(await profiles.ListAsync(GetUserId(user), cancellationToken)));

        group.MapGet("/{id:guid}", async (Guid id, ProfilesService profiles, ClaimsPrincipal user, CancellationToken cancellationToken) =>
            await profiles.GetAsync(GetUserId(user), id, cancellationToken) is { } detail
                ? Results.Ok(detail)
                : Results.NotFound());

        group.MapPost("/", async (
            ProfileUploadRequest body,
            ProfilesService profiles,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            if (ToProblem(ProfilesService.Validate(body.GameId, body.Name, body.Content)) is { } problem)
            {
                return problem;
            }

            var (result, summary) = await profiles.CreateAsync(
                GetUserId(user), body.GameId!, body.Name!, body.Content!, cancellationToken);

            return result == ProfileWriteResult.LimitReached
                ? Results.Problem(
                    title: "Profile limit reached",
                    detail: $"An account can keep at most {ProfilesService.MaxProfilesPerAccount} saved profiles.",
                    statusCode: StatusCodes.Status403Forbidden)
                : Results.Created($"/api/profiles/{summary!.Id}", summary);
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            ProfileUploadRequest body,
            ProfilesService profiles,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            if (ToProblem(ProfilesService.Validate(body.GameId, body.Name, body.Content)) is { } problem)
            {
                return problem;
            }

            var (result, summary) = await profiles.UpdateAsync(
                GetUserId(user), id, body.GameId!, body.Name!, body.Content!, cancellationToken);

            return result == ProfileWriteResult.NotFound ? Results.NotFound() : Results.Ok(summary);
        });

        group.MapDelete("/{id:guid}", async (Guid id, ProfilesService profiles, ClaimsPrincipal user, CancellationToken cancellationToken) =>
            await profiles.DeleteAsync(GetUserId(user), id, cancellationToken) ? Results.NoContent() : Results.NotFound());
    }

    private static Guid GetUserId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    private static IResult? ToProblem(ProfileValidationError error) => error switch
    {
        ProfileValidationError.None => null,
        ProfileValidationError.InvalidGameId => Results.ValidationProblem(
            new Dictionary<string, string[]> { ["gameId"] = ["Required, at most 32 characters."] }),
        ProfileValidationError.InvalidName => Results.ValidationProblem(
            new Dictionary<string, string[]> { ["name"] = ["Required, at most 100 characters."] }),
        ProfileValidationError.EmptyContent => Results.ValidationProblem(
            new Dictionary<string, string[]> { ["content"] = ["Required."] }),
        ProfileValidationError.ContentTooLarge => Results.Problem(
            title: "Profile too large",
            detail: $"A profile's content must be at most {ProfilesService.MaxContentBytes / 1024} KB.",
            statusCode: StatusCodes.Status413PayloadTooLarge),
        ProfileValidationError.InvalidContent => Results.ValidationProblem(
            new Dictionary<string, string[]> { ["content"] = ["Not a valid profile file."] }),
        ProfileValidationError.NotSanitized => Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                ["content"] = ["Contains an unredacted identifier (Steam/Ubisoft id, file path, or similar); sanitize before uploading."],
            }),
        _ => throw new ArgumentOutOfRangeException(nameof(error)),
    };
}
