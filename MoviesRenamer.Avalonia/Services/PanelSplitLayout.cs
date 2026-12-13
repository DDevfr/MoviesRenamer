namespace MoviesRenamer.Avalonia.Services;

/// <summary>
/// Partage de la hauteur entre les cartes "Movie Match" et "Activity Log", exprimé par les
/// poids <c>Star</c> de leurs deux lignes de grille. Les poids par défaut sont des constantes
/// jamais modifiées : <see cref="Reset"/> y revient toujours exactement.
/// Classe pure, sans dépendance : ni persistance (voir <see cref="IPanelSplitStore"/>) ni UI.
/// </summary>
public sealed class PanelSplitLayout
{
    public const double DefaultMovieMatchWeight = 2;
    public const double DefaultActivityLogWeight = 1.3;

    /// <summary>Part minimale (et, symétriquement, maximale) laissée à chaque carte.</summary>
    public const double MinRatio = 0.15;
    public const double MaxRatio = 1 - MinRatio;

    public double MovieMatchWeight { get; private set; } = DefaultMovieMatchWeight;
    public double ActivityLogWeight { get; private set; } = DefaultActivityLogWeight;

    /// <summary>Part de "Movie Match" dans la hauteur totale des deux cartes.</summary>
    public double Ratio => MovieMatchWeight / (MovieMatchWeight + ActivityLogWeight);

    public static double DefaultRatio => DefaultMovieMatchWeight / (DefaultMovieMatchWeight + DefaultActivityLogWeight);

    /// <summary>
    /// Retient de nouveaux poids, tels que les écrit le <c>GridSplitter</c> (hauteurs en pixels
    /// exprimées en <c>Star</c>). Une valeur négative, nulle ou non finie est ignorée.
    /// </summary>
    public void SetMovieMatchWeight(double weight)
    {
        if (IsValidWeight(weight))
            MovieMatchWeight = weight;
    }

    public void SetActivityLogWeight(double weight)
    {
        if (IsValidWeight(weight))
            ActivityLogWeight = weight;
    }

    /// <summary>
    /// Applique une proportion sauvegardée. <c>null</c> ou une valeur non finie redonne la taille
    /// par défaut ; sinon la proportion est bornée entre <see cref="MinRatio"/> et <see cref="MaxRatio"/>.
    /// </summary>
    public void ApplyRatio(double? ratio)
    {
        if (ratio is not { } value || !double.IsFinite(value))
        {
            Reset();
            return;
        }

        var clamped = Math.Clamp(value, MinRatio, MaxRatio);
        MovieMatchWeight = clamped;
        ActivityLogWeight = 1 - clamped;
    }

    public void Reset()
    {
        MovieMatchWeight = DefaultMovieMatchWeight;
        ActivityLogWeight = DefaultActivityLogWeight;
    }

    private static bool IsValidWeight(double weight) => double.IsFinite(weight) && weight > 0;
}
