namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class UnmatchedReceiptItem
    {
        public int Id { get; set; }
        public string? ReceiptIic { get; set; }
        public string? NazivProdavnice { get; set; }
        public string NazivStavke { get; set; } = null!;
        public decimal CijenaPoKomadu { get; set; }
        public decimal? CijenaUkupno { get; set; }
        public decimal? RegularnaCijena { get; set; }
        public decimal? Popust { get; set; }
        public decimal? Kolicina { get; set; }
        public string? JedinicaMjere { get; set; }
        public DateTime Datum { get; set; } = DateTime.Now;
        public bool IsMatched { get; set; } = false;
        public int? MatchedProductId { get; set; }
        public DateTime? MatchedAt { get; set; }
    }
}