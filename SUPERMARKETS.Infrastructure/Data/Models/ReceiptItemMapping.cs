namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class ReceiptItemMapping
    {
        public int Id { get; set; }
        public string ReceiptName { get; set; } = null!;
        public int ProductId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Product? Product { get; set; }
    }
}