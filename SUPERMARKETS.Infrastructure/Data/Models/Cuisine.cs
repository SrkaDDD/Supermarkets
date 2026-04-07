namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class Cuisine
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;           // "Crnogorska"
        public string CuisineKey { get; set; } = null!;    // "montenegrin"

        public ICollection<Meal> Meals { get; set; } = new List<Meal>();
    }
}
