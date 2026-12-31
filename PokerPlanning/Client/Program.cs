using PokerPlanning.Client.Services.Interfaces;
using System.Globalization;
using Blazored.LocalStorage;
using Microsoft.JSInterop;
using Microsoft.Extensions.Logging;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddScoped<LanguagePreferenceService>();
builder.Services.AddScoped<IHubService, HubService>();
builder.Services.AddMudServices();
builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopRight;
    config.SnackbarConfiguration.PreventDuplicates = false;
    config.SnackbarConfiguration.NewestOnTop = false;
    config.SnackbarConfiguration.ShowCloseIcon = true;
    config.SnackbarConfiguration.VisibleStateDuration = 5;
    config.SnackbarConfiguration.HideTransitionDuration = 2;
    config.SnackbarConfiguration.ShowTransitionDuration = 2;
    config.SnackbarConfiguration.SnackbarVariant = Variant.Outlined;
});

var host = builder.Build();
var localStorage = host.Services.GetRequiredService<ILocalStorageService>();
var savedCulture = await localStorage.GetItemAsync<string>(LanguagePreferenceService.StorageKey);
var culture = LanguagePreferenceService.ResolveCulture(savedCulture);
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
CultureInfo.CurrentCulture = culture;
CultureInfo.CurrentUICulture = culture;
try
{
    await host.Services.GetRequiredService<IJSRuntime>()
        .InvokeVoidAsync("setDocumentCulture", culture.Name, culture.TextInfo.IsRightToLeft);
}
catch (JSException ex)
{
    host.Services.GetRequiredService<ILogger<Program>>()
        .LogWarning(ex, "Unable to set the document language and direction.");
}

await host.RunAsync();
