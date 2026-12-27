using System.Globalization;
using System.Text.RegularExpressions;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Core;

/// <summary>
/// Construit le nom d'un épisode à partir des tokens {sn} (nom de la série), {y} (année), {r} ou {r:n.n} (note de la
/// série), {sa} (saison), {ep} (épisode) et {te} (titre de l'épisode). Un token inconnu reste tel quel, comme pour
/// les films.
/// </summary>
public class BuildEpisodeFileName(string format) : IBuildEpisodeFileName
{
    private static readonly Regex Token = new(@"\{(?<name>sn|sa|ep|te|y|r)(?::[^{}]*)?\}");
    private static readonly Regex EmptyBrackets = new(@"\(\s*\)|\[\s*\]");

    public string Build(SeriesInformation series, int season, IReadOnlyList<EpisodeInformation> episodes)
    {
        // Parenthèses d'une année ou d'une note absente : retirées du format, jamais d'un titre
        var usableFormat = EmptyBrackets.Replace(
            Token.Replace(format, token => IsMissing(token, series) ? "" : token.Value), "");

        return Token.Replace(usableFormat, token => token.Groups["name"].Value switch
        {
            "sn" => series.Title ?? "",
            "y" => series.Year.ToString(CultureInfo.InvariantCulture),
            "r" => series.Rating?.ToString("0.0", CultureInfo.InvariantCulture) ?? "",
            "sa" => season.ToString("00", CultureInfo.InvariantCulture),
            // Le « E » du format précède le premier numéro ; les suivants ont le leur : S01E01E02
            "ep" => string.Join("E", episodes.Select(episode => episode.Number.ToString("00", CultureInfo.InvariantCulture))),
            "te" => string.Join(" & ", episodes.Select(episode => episode.Title).Where(title => !string.IsNullOrWhiteSpace(title))),
            _ => token.Value
        }).Trim().TrimEnd(' ', '-'); // tiret resté seul quand l'épisode n'a pas de titre
    }

    private static bool IsMissing(Match token, SeriesInformation series) => token.Groups["name"].Value switch
    {
        "y" => series.Year == 0,
        "r" => series.Rating == null,
        _ => false
    };
}
