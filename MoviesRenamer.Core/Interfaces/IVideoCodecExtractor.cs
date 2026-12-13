namespace MoviesRenamer.Core.Interfaces;

public interface IVideoCodecExtractor
{
    string Extract(MediaInfoSession? session = null);
}
