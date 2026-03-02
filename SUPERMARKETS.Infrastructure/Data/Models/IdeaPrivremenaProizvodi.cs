using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class IdeaPrivremenaProizvodi
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Picture { get; set; }

    public string? Opis { get; set; }

    public string? Kategorija { get; set; }

    public DateTime? DatumUnosa { get; set; }

    public decimal? CijenaPoKomadu { get; set; }

    public decimal? Popust { get; set; }

    public decimal? Kolicina { get; set; }

    public decimal? CijenaUkupno { get; set; }

    public int? ProductId { get; set; }

    public int? SellerId { get; set; }

    public string? SourceUrl { get; set; }

    public DateTime? TimeOfInsert { get; set; }

    public bool? Inserted { get; set; }
}
