using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Shared.Auth;

namespace Synex.Server.Auth;

/// <summary>The OAuth client ID Synex's own client signs in with.</summary>
public sealed class GoogleAuthOptions
{
    public string? ClientId { get; set; }
}

/// <summary>
/// Registration and route of Google sign-in. The client does the interactive Google
/// sign-in itself (G2) and sends us the resulting ID token; we only verify it.
/// </summary>
public static class GoogleAuth
{
    public static IServiceCollection AddGoogleAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration.GetSection("Google").Get<GoogleAuthOptions>() ?? new GoogleAuthOptions());
        return services;
    }

    public static void MapGoogleAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/google", async (
            GoogleSignInRequest body,
            GoogleAuthOptions options,
            SynexDbContext db,
            TokenService tokens,
            TimeProvider time,
            ILogger<GoogleSignInRequest> logger,
            CancellationToken cancellationToken) =>
        {
            // Not configured yet (VERIFY in docs/PROGRESS.md): refuse cleanly instead of
            // calling Google with a null audience.
            if (string.IsNullOrWhiteSpace(options.ClientId))
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            if (string.IsNullOrWhiteSpace(body.IdToken))
            {
                return Results.Unauthorized();
            }

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    body.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings { Audience = [options.ClientId] });
            }
            catch (InvalidJwtException ex)
            {
                logger.LogInformation(ex, "Rejected a Google sign-in token.");
                return Results.Unauthorized();
            }

            if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
            {
                return Results.Unauthorized();
            }

            var email = payload.Email.ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(
                u => u.GoogleSubject == payload.Subject || u.Email == email, cancellationToken);

            if (user is null)
            {
                user = new User { Email = email, GoogleSubject = payload.Subject, CreatedAtUtc = time.GetUtcNow() };
                db.Users.Add(user);
            }
            else if (user.GoogleSubject is null)
            {
                // An email-OTP account signing in with Google for the first time: link it.
                user.GoogleSubject = payload.Subject;
            }

            await db.SaveChangesAsync(cancellationToken);

            var result = await tokens.IssueTokensAsync(user, cancellationToken);
            return Results.Ok(new SignInResponse(user.Id, result.AccessToken, result.AccessTokenExpiresAtUtc, result.RefreshToken));
        });
    }
}
