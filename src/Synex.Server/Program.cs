using Synex.Server.Auth;
using Synex.Server.Data;

var builder = WebApplication.CreateBuilder(args);

// Requests are small; profile uploads (F4) fit well within this.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1024 * 1024);

builder.Services.AddEmailAuth(builder.Configuration, builder.Environment);
builder.Services.AddSynexDatabase(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<SynexDbContext>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRateLimiter();

app.MapHealthChecks("/health");
app.MapEmailAuth();

await app.Services.InitializeDatabaseAsync();

app.Run();
