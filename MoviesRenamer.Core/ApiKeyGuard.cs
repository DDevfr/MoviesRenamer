using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

/// <summary>
/// Signale de la même façon, pour tous les providers, une clé API absente au moment de la recherche.
/// </summary>
public static class ApiKeyGuard
{
    /// <exception cref="InvalidOperationException">La clé est vide ; le message est affiché tel quel à l'utilisateur.</exception>
    public static void EnsureConfigured(string? apiKey, string providerLabel)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(string.Format(CoreTexts.ApiKeyMissing, providerLabel));
    }
}
