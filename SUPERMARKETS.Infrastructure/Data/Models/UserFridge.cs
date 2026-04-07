using System;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public partial class UserFridge
    {
        
            public int Id { get; set; }
            public int? AccountId { get; set; }        // ← nullable sad
            public string? GoogleUserId { get; set; }  // ← novo
            public int? ProductId { get; set; }
            public decimal? Quantity { get; set; }
            public DateTime AddedDate { get; set; } = DateTime.Now;
            public string? AddedFromQr { get; set; }
            public string? NazivStavke { get; set; }
            public string? WeightType { get; set; } // Override kad DB nema TypeOfWeight
        public bool IsPantry { get; set; } = false; // true = kucna ostava (brasno, ulje, so...)
        public int? IngredientGroupId { get; set; }  // normalizovana grupa (Faza C)

            public virtual Account? Account { get; set; }
            public virtual Product? Product { get; set; }
        public virtual IngredientGroup? IngredientGroup { get; set; }
    }
}