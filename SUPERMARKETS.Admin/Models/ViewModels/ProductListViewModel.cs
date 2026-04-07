namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class ProductListViewModel
    {
        public IEnumerable<Product> Products { get; set; }
        public int ProductPerPage { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int PageCount()
        {
            return Convert.ToInt32(Math.Ceiling(Products.Count() / (double)ProductPerPage));
        }
        public IEnumerable<Product> PaginatedProducts()
        {
            int start = (CurrentPage - 1) * ProductPerPage;
            return Products.Skip(start).Take(ProductPerPage);/////ovdje maknuo .OrderBy(b => b.Id) iza Products
        }
    }
}
