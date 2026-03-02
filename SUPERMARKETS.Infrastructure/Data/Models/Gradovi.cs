using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Gradovi
{
    public int Id { get; set; }

    public string NazivGrada { get; set; } = null!;

    public string? Drzava { get; set; }
}
