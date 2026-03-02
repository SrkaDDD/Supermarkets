using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ActionLog
{
    public int Id { get; set; }

    public string? LoginUsername { get; set; }

    public DateTime ActionTime { get; set; }

    public string ActionType { get; set; } = null!;

    public string ActionDescription { get; set; } = null!;

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public bool IsAdmin { get; set; }

    public string? RequestUrl { get; set; }

    public string? ReferrerUrl { get; set; }

    public int? ExecutionDurationMs { get; set; }

    public string? AdditionalData { get; set; }

    public int? ProductId { get; set; }

    public int? PriceId { get; set; }

    public int? PhotoId { get; set; }

    public int? CategoryId { get; set; }

    public int? InvoiceId { get; set; }
}
