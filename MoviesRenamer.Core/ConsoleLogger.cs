using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Core;

public class ConsoleLogger : ILogger
{
    private readonly List<string> _logs = [];

    public void Log(string message)
    {
        _logs.Add(message);
        Console.WriteLine(message);
    }

    public IList<string> GetLogs() => _logs.AsReadOnly();

    public void Clear()
    {
        _logs.Clear();
    }
}