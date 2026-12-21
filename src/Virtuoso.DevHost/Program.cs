using MudBlazor.Services;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core;
using Virtuoso.UI.Services;
using Virtuoso.DevHost.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddSingleton<IKeySender, FakeKeySender>();
builder.Services.AddSingleton<IFilePicker, Virtuoso.DevHost.BrowserFilePicker>();
builder.Services.AddVirtuosoServices();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Virtuoso.UI.App).Assembly);

app.Run();
