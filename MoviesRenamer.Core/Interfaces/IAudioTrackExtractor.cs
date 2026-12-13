namespace MoviesRenamer.Core.Interfaces;

public interface IAudioTrackExtractor
{
    List<string?> Extract(MovieInformation movieInformation, MediaInfoSession? session = null);
}
