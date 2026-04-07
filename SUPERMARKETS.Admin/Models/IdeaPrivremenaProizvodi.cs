using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Admin.Models;

public partial class IdeaPrivremenaProizvodi
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Picture { get; set; }

    public string? Opis { get; set; }

    public string? Kategorija { get; set; }
}
