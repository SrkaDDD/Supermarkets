namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class UserFavorite
    {
        public int Id { get; set; }
        public int? AccountId { get; set; }
        public string? GoogleUserId { get; set; }
        public int ProductId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Account? Account { get; set; }
        public virtual Product? Product { get; set; }
    }
}
