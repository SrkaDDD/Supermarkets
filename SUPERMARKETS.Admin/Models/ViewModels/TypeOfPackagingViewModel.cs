using System.ComponentModel.DataAnnotations;

namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class TypeOfPackagingViewModel
    {
        [Required(ErrorMessage = "Tip pakovanja je obavezan.")]
        public string TypeOfPackaging { get; set; }

        [Required(ErrorMessage = "Tip težine je obavezan.")]
        public string TypeOfWeight { get; set; }

        [Required(ErrorMessage = "Težina je obavezna.")]
        [Range(0.001, 99999, ErrorMessage = "Unesite validnu težinu.")]
        public decimal Weight { get; set; }

        [Required(ErrorMessage = "Ukupna težina je obavezna.")]
        [Range(0.001, 99999, ErrorMessage = "Unesite validnu ukupnu težinu.")]
        public decimal TotalWeight { get; set; }

        [Required(ErrorMessage = "Broj proizvoda je obavezan.")]
        [Range(1, 1000, ErrorMessage = "Unesite broj između 1 i 1000.")]
        public int NumberOfProductsInPackaging { get; set; }
    }
}
