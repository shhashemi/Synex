using Synex.Server.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSynexDatabase(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<SynexDbContext>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.MapHealthChecks("/health");

await app.Services.InitializeDatabaseAsync();

app.Run();
