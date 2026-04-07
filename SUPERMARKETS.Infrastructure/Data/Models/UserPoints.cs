namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class UserPoints
    {
        public int Id { get; set; }
        public int? AccountId { get; set; }
        public string? GoogleUserId { get; set; }
        public int Points { get; set; } = 1;
        public string Source { get; set; } = null!; // "receipt_scan", "redeem", itd.
        public string? ReferenceId { get; set; }    // IIC računa
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
