using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Synex.Server.Admin;
using Synex.Server.Auth;

namespace Synex.Server.Pages.Admin;

[EnableRateLimiting(AdminAuth.LoginPolicy)]
public sealed class LoginModel(
    OtpService otp,
    AdminAccess access,
    IHostEnvironment environment,
    ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Code { get; set; }

    public bool CodeSent { get; private set; }

    public string? Error { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        // The same answer for everyone, so the page does not reveal who is an admin.
        if (await access.IsAdminAsync(Email, cancellationToken))
        {
            var result = await otp.RequestAsync(Email, cancellationToken);
            if (result != OtpRequestResult.Sent && environment.IsDevelopment())
            {
                logger.LogWarning("[DEV ONLY] No admin login code: {Result}.", result);
            }
        }
        else if (environment.IsDevelopment())
        {
            logger.LogWarning("[DEV ONLY] No admin login code: this email is not in Admin:Emails.");
        }

        CodeSent = true;
        return Page();
    }

    public async Task<IActionResult> OnPostVerifyAsync(CancellationToken cancellationToken)
    {
        var user = await otp.VerifyAsync(Email, Code?.Trim(), cancellationToken);
        if (user is null || !await access.IsAdminAsync(user.Email, cancellationToken))
        {
            CodeSent = true;
            Error = "کد پذیرفته نشد.";
            return Page();
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email)],
            AdminAuth.Scheme);
        await HttpContext.SignInAsync(AdminAuth.Scheme, new ClaimsPrincipal(identity));

        return RedirectToPage("/Admin/Index");
    }
}
