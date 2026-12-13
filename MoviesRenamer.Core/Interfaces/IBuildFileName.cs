namespace MoviesRenamer.Core.Interfaces;

public interface IBuildFileName
{
    string? Build(MovieInformation movieInformation);
}