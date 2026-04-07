using Microsoft.AspNetCore.Mvc;

namespace SUPERMARKETS.Api.Controllers;

[ApiController]
[Route("api/crashlog")]
public class CrashLogController : ControllerBase
{
    private readonly ILogger<CrashLogController> _logger;

    public CrashLogController(ILogger<CrashLogController> logger) => _logger = logger;

    /// <summary>
    /// Prima crash logove sa mobilne aplikacije (MAUI).
    /// Endpoint je namjerno bez autentifikacije — app može crashati i prije logina.
    /// </summary>
    [HttpPost]
    public IActionResult Post([FromBody] List<MauiCrashEntry> entries)
    {
        if (entries == null || entries.Count == 0)
            return BadRequest();

        foreach (var e in entries)
        {
            _logger.LogError(
                "[MAUI CRASH] {Time:u} | v{AppVersion} | {Platform} | {Device} | OS {OsVersion} | " +
                "Network={HasNetwork} | {ExceptionType}: {Message} | " +
                "Breadcrumbs: [{Breadcrumbs}] | " +
                "InnerException: {InnerException} | " +
                "StackTrace: {StackTrace}",
                e.Time, e.AppVersion, e.Platform, e.Device, e.OsVersion,
                e.HasNetwork, e.ExceptionType, e.Message,
                string.Join(" → ", e.Breadcrumbs ?? new()),
                e.InnerException ?? "-",
                e.StackTrace ?? "-");
        }

        return Ok(new { received = entries.Count });
    }
}

public class MauiCrashEntry
{
    public DateTime     Time           { get; set; }
    public string       AppVersion     { get; set; } = "";
    public string       OsVersion      { get; set; } = "";
    public string       Device         { get; set; } = "";
    public string       Platform       { get; set; } = "";
    public bool         HasNetwork     { get; set; }
    public string       ExceptionType  { get; set; } = "";
    public string       Message        { get; set; } = "";
    public string?      StackTrace     { get; set; }
    public string?      InnerException { get; set; }
    public List<string> Breadcrumbs    { get; set; } = new();
}
