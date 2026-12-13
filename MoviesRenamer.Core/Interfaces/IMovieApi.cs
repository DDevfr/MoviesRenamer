namespace MoviesRenamer.Core.Interfaces;

public interface IMovieApi
{
    string ProviderName { get; }
    MovieSearchCandidates SearchMovies(FileNameInformation fileNameInfo);
}