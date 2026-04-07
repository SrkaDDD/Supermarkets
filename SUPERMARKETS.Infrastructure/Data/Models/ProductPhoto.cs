using System;
using System.Collections.Generic;
namespace SUPERMARKETS.Infrastructure.Data.Models;
public partial class ProductPhoto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Name { get; set; } = null!;
    public bool Status { get; set; }
    public bool Featured { get; set; }
    public byte[]? Data { get; set; }
    public byte[]? DataMobile { get; set; }
    public byte[]? DataWeb { get; set; }
    public virtual Product Product { get; set; } = null!;
}