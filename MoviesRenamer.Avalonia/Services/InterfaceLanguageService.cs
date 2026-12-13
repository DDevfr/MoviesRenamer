using System.Collections;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Avalonia.Services;

public interface IInterfaceLanguageService
{
    /// <summary>
    /// Applique la langue du setting <see cref="AppSettingsData.InterfaceLanguage"/> à toute l'application,
    /// fenêtres ouvertes comprises. À appeler depuis le thread UI.
    /// </summary>
    void Apply(string? setting);
}

/// <summary>
/// Fixe la langue des textes lus par le code (<see cref="CoreTexts"/>, <see cref="UiTexts"/>) et publie ceux de
/// l'interface dans les ressources de l'application, où les vues les lisent avec
/// <c>{DynamicResource Txt.Clé}</c> : remplacer ce dictionnaire met à jour les fenêtres ouvertes.
/// </summary>
/// <param name="resources">Ressources de l'application.</param>
/// <param name="systemCulture">Langue du système, suivie quand le setting vaut <see cref="InterfaceLanguages.Auto"/>.</param>
/// <remarks>
/// La langue passe par la propriété <c>Culture</c> des classes de textes, commune à tous les threads, et non par
/// <see cref="CultureInfo.CurrentUICulture"/>, propre à chacun : une recherche en cours en tâche de fond la suit
/// aussi. Le format des nombres et des dates reste celui du système.
/// </remarks>
public sealed class InterfaceLanguageService(IResourceDictionary resources, CultureInfo systemCulture) : IInterfaceLanguageService
{
    public const string ResourcePrefix = "Txt.";

    private ResourceDictionary? _currentTexts;

    public void Apply(string? setting)
    {
        var culture = CultureInfo.GetCultureInfo(InterfaceLanguages.Resolve(setting, systemCulture).Code);
        CoreTexts.Culture = culture;
        UiTexts.Culture = culture;

        var texts = BuildTexts(culture);
        var index = _currentTexts == null ? -1 : resources.MergedDictionaries.IndexOf(_currentTexts);
        if (index < 0)
            resources.MergedDictionaries.Add(texts);
        else
            resources.MergedDictionaries[index] = texts;

        _currentTexts = texts;
    }

    private static ResourceDictionary BuildTexts(CultureInfo culture)
    {
        var texts = new ResourceDictionary();

        // Les clés viennent du fichier de repli (anglais), le seul garanti complet
        var keys = UiTexts.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .Select(entry => (string)entry.Key);
        foreach (var key in keys)
            texts[ResourcePrefix + key] = UiTexts.ResourceManager.GetString(key, culture);

        // Menu contextuel des champs de texte et du journal : textes du thème Fluent, en anglais par défaut
        texts["StringTextFlyoutCutText"] = UiTexts.ContextMenuCut;
        texts["StringTextFlyoutCopyText"] = UiTexts.ContextMenuCopy;
        texts["StringTextFlyoutPasteText"] = UiTexts.ContextMenuPaste;

        return texts;
    }
}
