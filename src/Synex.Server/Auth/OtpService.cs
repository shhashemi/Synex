using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Server.Email;
using Synex.Shared;

namespace Synex.Server.Auth;

public enum OtpRequestResult
{
    Sent,
    InvalidEmail,
    TooMany,
    SendFailed,
}

/// <summary>
/// Hashes codes with a server key. A six-digit code is trivial to recover from
/// a plain hash, so a leaked database alone must not be enough.
/// </summary>
public sealed class OtpHasher(byte[] key)
{
    public string Hash(string email, string code) =>
        Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{email}\n{code}")));
}

/// <summary>
/// One-time sign-in codes. Only the newest code of an address is accepted,
/// for <see cref="Lifetime"/> and at most <see cref="MaxAttempts"/> tries.
/// </summary>
public sealed class OtpService(
    SynexDbContext db,
    IEmailSender sender,
    OtpHasher hasher,
    TimeProvider time,
    ILogger<OtpService> logger)
{
    public const int CodeLength = 6;
    public const int MaxAttempts = 5;
    public const int MaxCodesPerHour = 5;

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);

    public async Task<OtpRequestResult> RequestAsync(string? email, CancellationToken cancellationToken = default)
    {
        if (Normalize(email) is not { } address)
        {
            return OtpRequestResult.InvalidEmail;
        }

        var now = time.GetUtcNow();
        var expired = now.AddDays(-1);
        await db.EmailOtps.Where(o => o.CreatedAtUtc < expired).ExecuteDeleteAsync(cancellationToken);

        var hourAgo = now.AddHours(-1);
        var resendLimit = now - ResendDelay;
        var recent = db.EmailOtps.Where(o => o.Email == address);
        if (await recent.AnyAsync(o => o.CreatedAtUtc > resendLimit, cancellationToken)
            || await recent.CountAsync(o => o.CreatedAtUtc > hourAgo, cancellationToken) >= MaxCodesPerHour)
        {
            return OtpRequestResult.TooMany;
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        var otp = new EmailOtp
        {
            Email = address,
            CodeHash = hasher.Hash(address, code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now + Lifetime,
        };
        db.EmailOtps.Add(otp);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await sender.SendAsync(
                address,
                $"کد ورود {Brand.InText}",
                $"کد ورود شما به {Brand.InText}: {code}\nاین کد تا ۱۰ دقیقه معتبر است. اگر شما درخواست نداده‌اید، این پیام را نادیده بگیرید.",
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Sending a sign-in code failed.");

            // A code nobody received must not count against the limits.
            db.EmailOtps.Remove(otp);
            await db.SaveChangesAsync(cancellationToken);
            return OtpRequestResult.SendFailed;
        }

        return OtpRequestResult.Sent;
    }

    /// <summary>Returns the signed-in user, creating it on first sign-in; null if the code is not accepted.</summary>
    public async Task<User?> VerifyAsync(string? email, string? code, CancellationToken cancellationToken = default)
    {
        if (Normalize(email) is not { } address || code is not { Length: CodeLength })
        {
            return null;
        }

        var otp = await db.EmailOtps.AsNoTracking()
            .Where(o => o.Email == address)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (otp is null)
        {
            return null;
        }

        // Count the attempt in one statement, so parallel guesses cannot exceed the limit.
        var now = time.GetUtcNow();
        var counted = await db.EmailOtps
            .Where(o => o.Id == otp.Id
                && o.ConsumedAtUtc == null
                && o.ExpiresAtUtc > now
                && o.FailedAttempts < MaxAttempts)
            .ExecuteUpdateAsync(
                s => s.SetProperty(o => o.FailedAttempts, o => o.FailedAttempts + 1),
                cancellationToken);

        if (counted == 0
            || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(otp.CodeHash),
                Encoding.ASCII.GetBytes(hasher.Hash(address, code))))
        {
            return null;
        }

        // Single use, even if the right code arrives twice at once.
        var consumed = await db.EmailOtps
            .Where(o => o.Id == otp.Id && o.ConsumedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.ConsumedAtUtc, (DateTimeOffset?)now), cancellationToken);
        if (consumed == 0)
        {
            return null;
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == address, cancellationToken);
        if (user is null)
        {
            user = new User { Email = address, CreatedAtUtc = now };
            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
        }

        return user;
    }

    /// <summary>The lowercase address, or null if it is not a plain email address.</summary>
    private static string? Normalize(string? email)
    {
        var text = email?.Trim();

        // Quoted local parts are refused: they are a known route for header injection.
        return text is { Length: > 0 and <= 254 }
            && !text.Contains('"', StringComparison.Ordinal)
            && MailAddress.TryCreate(text, out var parsed)
            && parsed.Address == text
                ? text.ToLowerInvariant()
                : null;
    }
}
