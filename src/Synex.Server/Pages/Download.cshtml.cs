using Microsoft.AspNetCore.Mvc.RazorPages;
using Synex.Server.Ads;

namespace Synex.Server.Pages;

/// <summary>The installer address comes from <c>Site:DownloadUrl</c>; HTTPS only.</summary>
public sealed class DownloadModel(IConfiguration configuration) : PageModel
{
    public string? DownloadUrl { get; private set; }

    public void OnGet()
    {
        var url = configuration["Site:DownloadUrl"];
        DownloadUrl = AdsService.IsSafeUrl(url) ? url : null;
    }
}
