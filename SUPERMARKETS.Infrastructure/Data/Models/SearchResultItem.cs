namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class SearchResultItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public string? ImageData { get; set; }
        public int PackagingId { get; set; }
        public ICollection<ProductSellerPriceHistory>? ProductSellerPriceHistories { get; set; }
    }
}
