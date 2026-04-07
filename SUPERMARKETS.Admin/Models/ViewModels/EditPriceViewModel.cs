using Microsoft.AspNetCore.Mvc.Rendering;

namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class EditPriceViewModel
    {
        public int Id { get; set; }

        public int SellerId { get; set; } // Selected Seller

        public decimal? RegularPrice { get; set; }

        public decimal Price { get; set; }

        public DateTime? StartPriceValidity { get; set; }

        public DateTime? EndPriceValidity { get; set; }

        // Optional: list of sellers for dropdown
        public List<SelectListItem> AvailableSellers { get; set; }

        public int? ReturnPage { get; set; }
        public int? ReturnProductId { get; set; }
    }
}
