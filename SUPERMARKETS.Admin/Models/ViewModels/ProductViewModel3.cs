using SUPERMARKETS.Admin.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class ProductViewModel3
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public string Description { get; set; }
        public string Manufacturer { get; set; }

        public int ProductNameId { get; set; }
        public int ManufacturerId { get; set; }
        public int CategoryId { get; set; }
        public bool Status { get; set; }
        public bool Featured { get; set; }
        public bool naMjeru { get; set; }
        public bool IsEdible { get; set; }

        public string? Sastav { get; set; }

        public decimal Price { get; set; }
        public decimal PriceOld { get; set; }
        public decimal PriceDiscountPercent { get; set; }

        public int PriceSellerId { get; set; }
        public DateTime? PriceDateStart { get; set; }
        public DateTime? PriceDateEnd { get; set; }

        public List<IFormFile> ProductPhotos { get; set; } = new();
        public int FeaturedPhotoIndex { get; set; }

        public string ShortDescription { get; set; }
        public string LongDescription { get; set; }

        // Pakovanje
        public int? PackagingId { get; set; }
        public string SelectedPackagingDisplay { get; set; }
        public List<PackagingViewModel> PackagingList { get; set; } = new();

        public List<ProductPhotoViewModel> Photos { get; set; } = new();
        public IEnumerable<SelectListItem> Manufacturers { get; set; }
        public IEnumerable<SelectListItem> Categories { get; set; }
    }
}
