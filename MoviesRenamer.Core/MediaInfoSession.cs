using System.Diagnostics;
using MediaInfo;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

/// <summary>
/// Encapsule une unique ouverture du fichier vidéo, partagée par tous les extracteurs de
/// métadonnées. Le coût de lecture est payé par le Open() natif (plusieurs secondes sur un gros
/// fichier) alors que les Get() suivants sont quasi gratuits : ouvrir une fois par extracteur
/// multipliait donc le temps d'analyse par le nombre d'extracteurs.
/// La session possède aussi le symlink temporaire et le handle TagLib du chemin de repli.
/// </summary>
public sealed class MediaInfoSession : IDisposable
{
    private readonly MediaInfo.MediaInfo _mediaInfo = new();
    private readonly Lazy<TagLib.File> _tagLibFile;
    private readonly string? _tempSymlinkPath;
    private readonly ILogger? _logger;
    private bool _disposed;

    public MediaInfoSession(string fullFileName, ILogger? logger = null)
    {
        _logger = logger;
        _tagLibFile = new Lazy<TagLib.File>(() => TagLib.File.Create(fullFileName));

        var sw = Stopwatch.StartNew();
        var safePath = MediaInfoPathHelper.GetSafePath(fullFileName, out _tempSymlinkPath);

        _mediaInfo.Option("Info_Parameters", "0"); // Désactive les paramètres supplémentaires
        _mediaInfo.Option("Internet", "0");        // Désactive les requêtes Internet (0 au lieu de "No")
        _mediaInfo.Option("Complete", "1");        // Active les informations complètes

        IsOpen = _mediaInfo.Open(safePath) != IntPtr.Zero;

        if (IsOpen)
        {
            // Le format du conteneur sert à la fois de sonde (le wrapper retourne
            // "Unable to load..." quand la lib native est absente) et d'information utile
            // pour distinguer les conteneurs MP4/QuickTime des autres.
            GeneralFormat = _mediaInfo.Get(StreamKind.General, 0, "Format");
            NativeLibraryMissing = GeneralFormat.Contains("Unable to load", StringComparison.OrdinalIgnoreCase);
        }

        _logger?.Log($"[META - Open (MediaInfo)] {string.Format(CoreTexts.MediaFileOpened, Path.GetFileName(fullFileName), IsOpen ? CoreTexts.Yes : CoreTexts.No, GeneralFormat)}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
    }

    /// <summary>
    /// Faux quand MediaInfo n'a pas pu ouvrir le fichier (handle nul).
    /// </summary>
    public bool IsOpen { get; }

    /// <summary>
    /// Vrai quand libmediainfo n'est pas installée : il faut alors passer par le repli TagLib.
    /// </summary>
    public bool NativeLibraryMissing { get; }

    /// <summary>
    /// Format du conteneur (Matroska, MPEG-4, AVI, ...), lu une seule fois à l'ouverture.
    /// </summary>
    public string GeneralFormat { get; } = string.Empty;

    /// <summary>
    /// Handle TagLib partagé du chemin de repli, ouvert au premier accès seulement.
    /// </summary>
    public TagLib.File TagLibFile => _tagLibFile.Value;

    public string Get(StreamKind streamKind, int streamNumber, string parameter)
        => _mediaInfo.Get(streamKind, streamNumber, parameter);

    public int CountGet(StreamKind streamKind) => _mediaInfo.CountGet(streamKind);

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _mediaInfo.Dispose();

        if (_tagLibFile.IsValueCreated)
        {
            try { _tagLibFile.Value.Dispose(); }
            catch (Exception ex) { _logger?.Log($"[META - Open (TagLib)] {string.Format(CoreTexts.CloseError, ex.Message)}"); }
        }

        if (_tempSymlinkPath == null)
            return;

        try { File.Delete(_tempSymlinkPath); }
        catch (IOException ex) { _logger?.Log($"[META - Open (MediaInfo)] {string.Format(CoreTexts.TemporaryLinkDeleteError, ex.Message)}"); }
        catch (UnauthorizedAccessException ex) { _logger?.Log($"[META - Open (MediaInfo)] {string.Format(CoreTexts.TemporaryLinkDeleteError, ex.Message)}"); }
    }
}
