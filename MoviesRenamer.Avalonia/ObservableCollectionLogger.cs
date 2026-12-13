using System.Collections.ObjectModel;
using Avalonia.Threading;

namespace MoviesRenamer.Avalonia;

public class ObservableCollectionLogger(ObservableCollection<string> collection) : ILogger
{
    /// <summary>
    /// Bloque le thread appelant jusqu'à ce que le message soit réellement ajouté à la
    /// collection : un simple Post (fire-and-forget) ne garantit pas que les messages émis
    /// depuis un thread d'arrière-plan soient traités avant ceux d'un appel ultérieur sur le
    /// thread UI, ce qui pouvait inverser l'ordre affiché (ex: [BUILD] avant les [META - ...]).
    /// </summary>
    public void Log(string message)
    {
        if (Dispatcher.UIThread.CheckAccess())
            collection.Add(message);
        else
            Dispatcher.UIThread.InvokeAsync(() => collection.Add(message)).GetAwaiter().GetResult();
    }

    public IList<string> GetLogs() => collection;

    public void Clear()
    {
        if (Dispatcher.UIThread.CheckAccess())
            collection.Clear();
        else
            Dispatcher.UIThread.Post(collection.Clear);
    }
}
