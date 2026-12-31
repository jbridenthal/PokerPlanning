using System.Globalization;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;

namespace PokerPlanning.Client.Services;

public sealed class LanguagePreferenceService(
    ILocalStorageService localStorage,
    NavigationManager navigationManager)
{
    public const string StorageKey = "PokerPlanning.Language";
    private const string ResourcePrefix = "AppStrings.";

    public static IReadOnlyList<LanguageOption> Languages { get; } =
        GeneratedLanguagePackCatalog.ResourceNames
            .Select(resourceName => resourceName[ResourcePrefix.Length..])
            .Select(cultureName => new LanguageOption(
                cultureName,
                CultureInfo.GetCultureInfo(cultureName).NativeName))
            .OrderBy(language => language.CultureName == "en" ? 0 : 1)
            .ThenBy(language => language.CultureName, StringComparer.Ordinal)
            .ToArray();

    public string CurrentCultureName => CultureInfo.CurrentUICulture.Name;

    public static CultureInfo ResolveCulture(string? cultureName)
    {
        var supportedCulture = Languages.FirstOrDefault(language =>
            string.Equals(language.CultureName, cultureName, StringComparison.OrdinalIgnoreCase));

        return CultureInfo.GetCultureInfo(supportedCulture?.CultureName ?? "en");
    }

    public async Task ChangeLanguageAsync(string cultureName)
    {
        var supportedCulture = Languages.FirstOrDefault(language =>
            string.Equals(language.CultureName, cultureName, StringComparison.OrdinalIgnoreCase));

        if (supportedCulture is null)
        {
            throw new ArgumentOutOfRangeException(nameof(cultureName), cultureName, "Unsupported language.");
        }

        if (string.Equals(CurrentCultureName, supportedCulture.CultureName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await localStorage.SetItemAsync(StorageKey, supportedCulture.CultureName);
        navigationManager.NavigateTo(navigationManager.Uri, forceLoad: true);
    }
}

public sealed record LanguageOption(string CultureName, string Name);
