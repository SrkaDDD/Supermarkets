namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class PriceIndexViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public List<ProductSellerPriceHistory> Prices { get; set; }

        public int? ReturnPage { get; set; }
        public int? ReturnProductId { get; set; }
    }
}
