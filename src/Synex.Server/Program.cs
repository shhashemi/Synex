using Synex.Server.Admin;
using Synex.Server.Ads;
using Synex.Server.Auth;
using Synex.Server.Data;
using Synex.Server.Definitions;
using Synex.Server.Errors;
using Synex.Server.Plans;
using Synex.Server.Profiles;
using Synex.Server.Updates;

// The signing tool shares this program but never starts the web server.
if (args is ["definitions", ..])
{
    Environment.ExitCode = DefinitionsCli.Run(args[1..], Console.Out);
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Requests are small; profile uploads (F4) fit well within this.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1024 * 1024);

builder.Services.AddTokenAuth(builder.Configuration, builder.Environment);
builder.Services.AddGoogleAuth(builder.Configuration);
builder.Services.AddEmailAuth(builder.Configuration, builder.Environment);
builder.Services.AddProfilesApi();
builder.Services.AddShareCodeApi();
builder.Services.AddAdsApi();
builder.Services.AddAdminPanel(builder.Configuration, builder.Environment);
builder.Services.AddDefinitionsApi(builder.Configuration, builder.Environment);
builder.Services.AddUpdatesApi(builder.Configuration, builder.Environment);
builder.Services.AddSynexDatabase(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<SynexDbContext>();

var app = builder.Build();

app.UseErrorPages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapEmailAuth();
app.MapGoogleAuth();
app.MapTokenAuth();
app.MapProfilesApi();
app.MapShareCodeApi();
app.MapDefinitionsApi();
app.MapEntitlements();
app.MapAdsApi();
app.MapUpdatesApi();
app.MapRazorPages();

await app.Services.InitializeDatabaseAsync();

app.Run();
