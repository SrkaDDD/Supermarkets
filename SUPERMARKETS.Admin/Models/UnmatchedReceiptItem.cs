using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SUPERMARKETS.Admin.Models
{
    [Table("UnmatchedReceiptItems")]
    public class UnmatchedReceiptItem
    {
        [Key]
        public int Id { get; set; }
        public string? ReceiptIic { get; set; }
        public string? NazivProdavnice { get; set; }
        public string NazivStavke { get; set; } = string.Empty;
        public decimal CijenaPoKomadu { get; set; }
        public decimal? RegularnaCijena { get; set; }  // ← dodaj ovo
        public string? Popust { get; set; }             // ← string, ne decimal
        public int? Kolicina { get; set; }              // ← dodaj ovo
        public DateTime Datum { get; set; } = DateTime.UtcNow;
        public DateTime? ValidTo { get; set; }
        public bool IsMatched { get; set; } = false;
        public int? MatchedProductId { get; set; }
        public DateTime? MatchedAt { get; set; }
    }
}
