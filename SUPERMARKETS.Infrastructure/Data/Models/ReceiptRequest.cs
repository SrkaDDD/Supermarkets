using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ReceiptRequest
{
    public int Id { get; set; }

    public string Url { get; set; } = null!;

    public bool IsProcessed { get; set; }

    public bool Processing { get; set; }

    public int? RetryCount { get; set; }

    public DateTime? LastAttemptDateTime { get; set; }

    public string? LoginUsername { get; set; }

    public DateTime? InsertedAt { get; set; }

    public string? Ipaddress { get; set; }
}
