namespace MoviesRenamer.Core.Interfaces;

public interface IVideoResolutionExtractor
{
    VideoScale Extract(MediaInfoSession? session = null);
}
