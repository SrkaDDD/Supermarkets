namespace SUPERMARKETS.Admin.Models.ViewModels
{
    public class ImportProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Picture { get; set; }
        public string? Opis { get; set; }
        public string? NazivProdavnice { get; set; }
        public decimal? CijenaPoKomadu { get; set; }
        public decimal? RegularnaCijena { get; set; }  // ← dodaj ovo
        public string? Popust { get; set; }
        public DateTime? Datum { get; set; }
        public DateTime? ValidTo { get; set; }
        public bool IsOrphan { get; set; }
    }
}