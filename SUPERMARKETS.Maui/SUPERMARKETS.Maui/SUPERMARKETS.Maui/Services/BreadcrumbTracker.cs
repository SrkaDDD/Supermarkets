namespace SUPERMARKETS.Maui.Services;

/// <summary>
/// Statički singleton — prati zadnjih 10 akcija korisnika.
/// Koristi se za crash logove da znamo šta se dešavalo prije pada.
/// </summary>
public sealed class BreadcrumbTracker
{
    public static readonly BreadcrumbTracker Instance = new();

    private readonly Queue<string> _crumbs = new();
    private const int Max = 10;

    private BreadcrumbTracker() { }

    public void Add(string action)
    {
        lock (_crumbs)
        {
            if (_crumbs.Count >= Max)
                _crumbs.Dequeue();
            _crumbs.Enqueue($"{DateTime.Now:HH:mm:ss} {action}");
        }
    }

    public List<string> Get()
    {
        lock (_crumbs)
            return _crumbs.ToList();
    }
}
