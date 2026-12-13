using System.Diagnostics;
using MediaInfo;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class VideoCodecExtractor(string fullFileName, ILogger? logger = null) : IVideoCodecExtractor
{
    /// <summary>
    /// Extrait le codec vidéo du fichier en utilisant MediaInfo.
    /// Si la session est fournie, elle est réutilisée pour éviter de rouvrir le fichier.
    /// Sinon, une session dédiée est créée le temps de l'extraction.
    /// </summary>
    /// <param name="session">
    /// Session partagée : quand elle est fournie, le fichier n'est pas réouvert. Sinon une session
    /// dédiée est créée le temps de l'extraction.
    /// </param>
    public string Extract(MediaInfoSession? session = null)
    {
        var videoCodec = string.Empty;
        var sw = Stopwatch.StartNew();

        using var ownedSession = session is null ? new MediaInfoSession(fullFileName, logger) : null;
        var mediaInfo = session ?? ownedSession!;

        try
        {
            if (!mediaInfo.IsOpen)
            {
                logger?.Log($"[META - Codec (MediaInfo)] ⚠ {string.Format(CoreTexts.MediaInfoOpenFailed, fullFileName)}");
                return videoCodec;
            }

            if (mediaInfo.NativeLibraryMissing)
            {
                logger?.Log($"[META - Codec (MediaInfo)] ⚠ {CoreTexts.MediaInfoLibraryMissing}");
                return videoCodec;
            }

            // Obtient les informations sur le codec vidéo
            var format = mediaInfo.Get(StreamKind.Video, 0, "Format");
            var formatProfile = mediaInfo.Get(StreamKind.Video, 0, "Format_Profile");
            var codecId = mediaInfo.Get(StreamKind.Video, 0, "CodecID");

            // Construction du nom du codec
            var codecInfo = new List<string>();

            if (!string.IsNullOrWhiteSpace(format))
                codecInfo.Add(format);
            if (!string.IsNullOrWhiteSpace(formatProfile))
                codecInfo.Add(formatProfile);
            if (!string.IsNullOrWhiteSpace(codecId))
                codecInfo.Add($"({codecId})");

            var codecName = string.Join(" ", codecInfo.Where(x => !string.IsNullOrWhiteSpace(x)));

            // Dictionnaire insensible à la casse
            var codecMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "AVC", "H264" },
                { "HEVC", "H265" },
                { "XVID", "Xvid" },
                { "MPEG-4 Visual", "Xvid" },
                { "MPEG video", "Mpeg" }
            };

            videoCodec = codecMap.GetValueOrDefault(format, format);

            logger?.Log($"[META - Codec (MediaInfo)] Format: {format}   -  CodecName: {codecName}   -  VideoCodec: {videoCodec}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
        }
        catch (Exception ex)
        {
            logger?.Log($"[META - Codec (MediaInfo)] {string.Format(CoreTexts.VideoCodecError, ex.Message)}");
        }

        return videoCodec;
    }
}
