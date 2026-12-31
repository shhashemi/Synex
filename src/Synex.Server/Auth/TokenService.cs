using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Synex.Server.Data;
using Synex.Shared.Auth;

namespace Synex.Server.Auth;

/// <summary>Issuer, audience and lifetimes shared by every token Synex hands out.</summary>
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "synex-server";

    public string Audience { get; set; } = "synex-client";

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 30;
}

/// <summary>
/// Issues short-lived JWT access tokens and long-lived opaque refresh tokens, and
/// rotates a refresh token on use. Only a refresh token's hash is kept (<see cref="RefreshToken"/>),
/// the same way <see cref="OtpService"/> keeps only a sign-in code's hash.
/// </summary>
public sealed class TokenService(SynexDbContext db, JwtOptions options, SymmetricSecurityKey signingKey, TimeProvider time)
{
    private const int RefreshTokenBytes = 32;

    /// <summary>Issues a fresh token pair for a user who just signed in.</summary>
    public async Task<TokenResponse> IssueTokensAsync(User user, CancellationToken cancellationToken = default)
    {
        var (access, expiresAt) = CreateAccessToken(user);
        var (entity, raw) = CreateRefreshToken(user);

        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return new TokenResponse(access, expiresAt, raw);
    }

    /// <summary>
    /// Validates a refresh token and rotates it: the old one is revoked and a new pair is
    /// issued. Returns null if the token is unknown, already revoked, or expired.
    /// </summary>
    public async Task<TokenResponse?> RefreshAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return null;
        }

        var hash = Hash(refreshToken);
        var now = time.GetUtcNow();
        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (token?.User is null || token.RevokedAtUtc is not null || token.ExpiresAtUtc <= now)
        {
            return null;
        }

        token.RevokedAtUtc = now;

        var (access, expiresAt) = CreateAccessToken(token.User);
        var (entity, raw) = CreateRefreshToken(token.User);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return new TokenResponse(access, expiresAt, raw);
    }

    private (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(User user)
    {
        var now = time.GetUtcNow();
        var expiresAt = now.AddMinutes(options.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("plan", user.PlanId.ToString(CultureInfo.InvariantCulture)),
            new Claim("admin", user.IsAdmin ? "1" : "0"),
        };

        var token = new JwtSecurityToken(
            options.Issuer,
            options.Audience,
            claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private (RefreshToken Entity, string Raw) CreateRefreshToken(User user)
    {
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        var now = time.GetUtcNow();

        return (new RefreshToken
        {
            UserId = user.Id,
            TokenHash = Hash(raw),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(options.RefreshTokenDays),
        }, raw);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

/// <summary>Registration of JWT issuing/validation and the stand-alone <c>/api/auth/refresh</c> route.</summary>
public static class TokenAuth
{
    private const int MinKeyLength = 32;

    public static IServiceCollection AddTokenAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        services.AddSingleton(jwt);

        var signingKey = new SymmetricSecurityKey(ReadKey(configuration, environment));
        services.AddSingleton(signingKey);
        services.AddScoped<TokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(bearer =>
            {
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = signingKey,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
        services.AddAuthorization();

        return services;
    }

    public static void MapTokenAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/refresh", async (RefreshRequest body, TokenService tokens, CancellationToken cancellationToken) =>
            await tokens.RefreshAsync(body.RefreshToken, cancellationToken) is { } result
                ? Results.Ok(result)
                : Results.Unauthorized());

        // Lets the client (and this run's VERIFY check) confirm an access token is accepted.
        app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
                Results.Ok(new { UserId = user.FindFirstValue(JwtRegisteredClaimNames.Sub) }))
            .RequireAuthorization();
    }

    private static byte[] ReadKey(IConfiguration configuration, IHostEnvironment environment)
    {
        var key = configuration["Jwt:SigningKey"];

        if (key is { Length: >= MinKeyLength })
        {
            return Encoding.UTF8.GetBytes(key);
        }

        // In development a per-run key is enough: tokens just stop verifying on restart.
        return string.IsNullOrEmpty(key) && environment.IsDevelopment()
            ? RandomNumberGenerator.GetBytes(MinKeyLength)
            : throw new InvalidOperationException($"Jwt:SigningKey must be at least {MinKeyLength} characters.");
    }
}
