using SecretHitler.Infrastructure;
using SecretHitler.Web.Components;
using SecretHitler.Web.Endpoints;
using SecretHitler.Web.Services;
using SecretHitler.Web.ViewModels;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Clean Architecture layers + MVVM ViewModels
builder.Services.AddSecretHitlerCore();
builder.Services.AddScoped<IBrowserInteropService, BrowserInteropService>();
builder.Services.AddScoped<GameViewModel>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapGet("/api/health", () => Results.Ok(new { ok = true, framework = ".NET 10 Clean Architecture + MVVM" }));
app.MapAuthEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
