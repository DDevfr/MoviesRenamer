namespace MoviesRenamer.Core.Interfaces
{
    public interface IFileNameCleaner
    {
        FileNameInformation Cleanup(string fileName);
    }
}