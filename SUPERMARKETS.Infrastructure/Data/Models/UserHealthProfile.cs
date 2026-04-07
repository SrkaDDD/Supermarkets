namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class UserHealthProfile
    {
        public int Id { get; set; }
        public int? AccountId { get; set; }
        public string? GoogleUserId { get; set; }
        public bool HasDiabetes { get; set; }
        public bool IsVegetarian { get; set; }
        public bool IsVegan { get; set; }
        public bool IsLactoseIntolerant { get; set; }
        public bool IsGlutenIntolerant { get; set; }
        public string? Allergies { get; set; }
        public string? DietaryNotes { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
