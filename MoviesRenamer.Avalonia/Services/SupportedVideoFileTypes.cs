namespace MoviesRenamer.Avalonia.Services;

/// <summary>
/// Source unique de vérité pour les extensions de fichiers vidéo supportées par l'application.
/// Utilisée à la fois par le sélecteur de fichiers (bouton OPEN) et par le filtrage des
/// fichiers déposés par glisser-déposer, afin d'éviter toute duplication (principe OCP :
/// ajouter un format supporté ne nécessite de modifier qu'un seul endroit).
/// </summary>
public static class SupportedVideoFileTypes
{
    public static readonly IReadOnlyList<string> Extensions =
        [".mp4", ".mkv", ".avi", ".mov", ".flv", ".wmv", ".webm"];
}
