using System.Diagnostics;
using MediaInfo;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class VideoResolutionExtractor(string fullFileName, ILogger? logger = null) : IVideoResolutionExtractor
{
    /// <summary>
    /// TagLib choisit son parseur (Matroska, MP4, ...) uniquement d'après l'extension du fichier.
    /// Si un fichier est mal étiqueté (ex: contenu MP4 avec une extension .mkv), TagLib retourne une
    /// résolution 0x0 sans erreur. MediaInfo détecte le format via son contenu réel (magic bytes),
    /// donc on l'utilise en priorité et on ne retombe sur TagLib qu'en cas d'échec de MediaInfo.
    /// </summary>
    /// <param name="session">
    /// Session partagée : quand elle est fournie, le fichier n'est pas réouvert. Sinon une session
    /// dédiée est créée le temps de l'extraction.
    /// </param>
    public VideoScale Extract(MediaInfoSession? session = null)
    {
        var sw = Stopwatch.StartNew();
        using var ownedSession = session is null ? new MediaInfoSession(fullFileName, logger) : null;
        var mediaInfo = session ?? ownedSession!;

        try
        {
            if (!mediaInfo.IsOpen)
            {
                logger?.Log($"[META - Resolution (MediaInfo)] ⚠ {string.Format(CoreTexts.MediaInfoOpenFailed, fullFileName)}");
                return ExtractFromTagLib(mediaInfo);
            }

            if (mediaInfo.NativeLibraryMissing)
            {
                logger?.Log($"[META - Resolution (MediaInfo)] ⚠ {CoreTexts.MediaInfoLibraryMissing}");
                return ExtractFromTagLib(mediaInfo);
            }

            var widthStr = mediaInfo.Get(StreamKind.Video, 0, "Width");
            var heightStr = mediaInfo.Get(StreamKind.Video, 0, "Height");

            if (int.TryParse(widthStr, out var width) && int.TryParse(heightStr, out var height) && width > 0 && height > 0)
            {
                logger?.Log($"[META - Resolution (MediaInfo)] {string.Format(CoreTexts.VideoSize, width, height)}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
                return new VideoScale { Width = width, Height = height };
            }

            logger?.Log($"[META - Resolution (MediaInfo)] ⚠ {string.Format(CoreTexts.ResolutionNotFound, fullFileName)}");
            return ExtractFromTagLib(mediaInfo);
        }
        catch (Exception ex)
        {
            logger?.Log($"[META - Resolution (MediaInfo)] {string.Format(CoreTexts.ResolutionError, ex.Message)}");
            return ExtractFromTagLib(mediaInfo);
        }
    }

    private VideoScale ExtractFromTagLib(MediaInfoSession session)
    {
        try
        {
            return new VideoScale
            {
                Height = session.TagLibFile.Properties.VideoHeight,
                Width = session.TagLibFile.Properties.VideoWidth
            };
        }
        catch (Exception ex)
        {
            logger?.Log($"[META - Resolution (TagLib)] {string.Format(CoreTexts.TagLibFallbackError, ex.Message)}");
            return new VideoScale();
        }
    }
}

public class VideoScale
{
    public int Height;
    public int Width;
}
