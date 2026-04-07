using System.Text.Json;
using System.Text.Json.Serialization;

namespace SUPERMARKETS.Maui.Services;

/// <summary>
/// Piše crash logove u lokalni JSON fajl na uređaju.
/// Fajl se uploaduje na server pri sljedećem startu aplikacije, pa briše.
/// </summary>
public static class CrashLogger
{
    private static readonly string LogPath = Path.Combine(
        FileSystem.AppDataDirectory, "crash_pending.json");

    private static readonly JsonSerializerOptions _json = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Zabilježi crash. Poziva se iz global exception handlera.
    /// Nikad ne baca izuzetak — ako logger pukne ne smijemo izazvati rekurziju.
    /// </summary>
    public static void Save(Exception? ex)
    {
        try
        {
            var entry = new CrashEntry
            {
                Time           = DateTime.UtcNow,
                AppVersion     = AppInfo.Current.VersionString,
                OsVersion      = DeviceInfo.Current.VersionString,
                Device         = $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}".Trim(),
                Platform       = DeviceInfo.Current.Platform.ToString(),
                HasNetwork     = Connectivity.Current.NetworkAccess == NetworkAccess.Internet,
                ExceptionType  = ex?.GetType().Name ?? "Unknown",
                Message        = ex?.Message ?? "No message",
                StackTrace     = ex?.StackTrace ?? "",
                InnerException = ex?.InnerException?.Message,
                Breadcrumbs    = BreadcrumbTracker.Instance.Get()
            };

            var existing = ReadExisting();
            existing.Add(entry);

            File.WriteAllText(LogPath, JsonSerializer.Serialize(existing, _json));
        }
        catch { /* ne crashuj u crash handleru */ }
    }

    /// <summary>
    /// Dohvati sve nesinhronizovane logove. Vraća null ako nema ništa.
    /// </summary>
    public static List<CrashEntry>? GetPending()
    {
        try
        {
            if (!File.Exists(LogPath)) return null;
            var json = File.ReadAllText(LogPath);
            var entries = JsonSerializer.Deserialize<List<CrashEntry>>(json, _json);
            return entries?.Count > 0 ? entries : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Briše lokalne logove nakon uspješnog uploada.
    /// </summary>
    public static void Clear()
    {
        try { File.Delete(LogPath); }
        catch { }
    }

    private static List<CrashEntry> ReadExisting()
    {
        try
        {
            if (!File.Exists(LogPath)) return new();
            var json = File.ReadAllText(LogPath);
            return JsonSerializer.Deserialize<List<CrashEntry>>(json, _json) ?? new();
        }
        catch { return new(); }
    }
}

public class CrashEntry
{
    public DateTime      Time           { get; set; }
    public string        AppVersion     { get; set; } = "";
    public string        OsVersion      { get; set; } = "";
    public string        Device         { get; set; } = "";
    public string        Platform       { get; set; } = "";
    public bool          HasNetwork     { get; set; }
    public string        ExceptionType  { get; set; } = "";
    public string        Message        { get; set; } = "";
    public string        StackTrace     { get; set; } = "";
    public string?       InnerException { get; set; }
    public List<string>  Breadcrumbs    { get; set; } = new();
}
