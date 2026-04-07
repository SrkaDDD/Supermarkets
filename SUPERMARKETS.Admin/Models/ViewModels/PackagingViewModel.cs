namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class PackagingViewModel
    {
        public int Id { get; set; }
        public string TypeOfPackaging { get; set; }
        public string TypeOfWeight { get; set; }
        public decimal Weight { get; set; }
        public decimal TotalWeight { get; set; }
        public int NumberOfProductsInPackaging { get; set; }

        public string DisplayText => $"{TypeOfPackaging} - {TypeOfWeight} - {Weight}g × {NumberOfProductsInPackaging}";
    }
}
