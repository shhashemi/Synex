using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Synex.Server.Email;
using Synex.Shared.Auth;

namespace Synex.Server.Auth;

/// <summary>Registration and routes of email-code sign-in.</summary>
public static class EmailAuth
{
    private const string RequestPolicy = "otp-request";
    private const string VerifyPolicy = "otp-verify";
    private const int MinKeyLength = 32;

    public static IServiceCollection AddEmailAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var smtp = configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
        services.AddSingleton(smtp);

        if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(smtp.Host))
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }

        services.AddSingleton(new OtpHasher(ReadKey(configuration, environment)));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<OtpService>();

        // Per client address. Generous, because a whole gaming cafe shares one.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RequestPolicy, context => PerAddress(context, 20));
            options.AddPolicy(VerifyPolicy, context => PerAddress(context, 40));
        });

        return services;
    }

    public static void MapEmailAuth(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth/email");

        group.MapPost("/request", async (EmailCodeRequest body, OtpService otp, CancellationToken cancellationToken) =>
            await otp.RequestAsync(body.Email, cancellationToken) switch
            {
                OtpRequestResult.Sent => Results.Accepted(),
                OtpRequestResult.InvalidEmail => Results.BadRequest(),
                OtpRequestResult.TooMany => Results.StatusCode(StatusCodes.Status429TooManyRequests),
                _ => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
            })
            .RequireRateLimiting(RequestPolicy);

        group.MapPost("/verify", async (
                EmailCodeVerification body,
                OtpService otp,
                TokenService tokens,
                CancellationToken cancellationToken) =>
            {
                if (await otp.VerifyAsync(body.Email, body.Code, cancellationToken) is not { } user)
                {
                    return Results.Unauthorized();
                }

                var result = await tokens.IssueTokensAsync(user, cancellationToken);
                return Results.Ok(new SignInResponse(user.Id, result.AccessToken, result.AccessTokenExpiresAtUtc, result.RefreshToken));
            })
            .RequireRateLimiting(VerifyPolicy);
    }

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(10) });

    private static byte[] ReadKey(IConfiguration configuration, IHostEnvironment environment)
    {
        var key = configuration["Otp:HashKey"];

        if (key is { Length: >= MinKeyLength })
        {
            return Encoding.UTF8.GetBytes(key);
        }

        // In development a per-run key is enough: codes just expire on restart.
        return string.IsNullOrEmpty(key) && environment.IsDevelopment()
            ? RandomNumberGenerator.GetBytes(MinKeyLength)
            : throw new InvalidOperationException($"Otp:HashKey must be at least {MinKeyLength} characters.");
    }
}
