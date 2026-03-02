using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Code
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string? Qrcode { get; set; }

    public string? Barcode { get; set; }

    public string? Code1 { get; set; }

    public virtual Product Product { get; set; } = null!;
}
