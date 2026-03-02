using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductUrl
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string? Url1 { get; set; }

    public string? Url2 { get; set; }

    public string? Url3 { get; set; }

    public string? Url4 { get; set; }

    public string? Url5 { get; set; }

    public string? Url6 { get; set; }

    public string? Url7 { get; set; }

    public string? Url8 { get; set; }

    public string? Url9 { get; set; }

    public string? Url10 { get; set; }

    public virtual Product Product { get; set; } = null!;
}
