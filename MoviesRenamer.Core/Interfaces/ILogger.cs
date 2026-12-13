namespace MoviesRenamer.Core.Interfaces
{
    public interface ILogger
    {
        void Log(string message);
        IList<string> GetLogs();
        void Clear();
    }
}
