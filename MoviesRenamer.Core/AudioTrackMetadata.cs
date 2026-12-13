namespace MoviesRenamer.Core;

/// <summary>
/// Métadonnées d'une piste audio telles que lues par MediaInfo, avant la résolution de sa langue.
/// </summary>
/// <param name="Index">Position de la piste audio dans le fichier (0 = première piste audio).</param>
/// <param name="Title">Champ Title : texte libre écrit par l'encodeur ou le ripper.</param>
/// <param name="LanguageName">Champ Language/String : nom anglais de la langue calculé par MediaInfo.</param>
/// <param name="IsoCode">Champ Language/String3 : code ISO 639-2 calculé par MediaInfo.</param>
/// <param name="IsDefault">Piste marquée Default=Yes.</param>
public sealed record AudioTrackMetadata(int Index, string? Title, string? LanguageName, string? IsoCode, bool IsDefault);
