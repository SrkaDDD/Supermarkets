using System;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public partial class UserFridge
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public int ProductId { get; set; }
        public decimal? Quantity { get; set; }
        public DateTime AddedDate { get; set; }
        public string? AddedFromQr { get; set; }

        public virtual Account Account { get; set; } = null!;
        public virtual Product Product { get; set; } = null!;
    }
}