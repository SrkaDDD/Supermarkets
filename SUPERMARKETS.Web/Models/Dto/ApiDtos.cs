using System.Text.Json.Serialization;

namespace SUPERMARKETS.Web.Models.Dto;

// ─── AUTH ─────────────────────────────────────────────────────────────────────

public class LoginResponseDto
{
    public string? Token { get; set; }
    public LoginUserDto? User { get; set; }

    // Convenience helpers
    public string? Email => User?.Email;
    public string? FullName => $"{User?.FirstName} {User?.LastName}".Trim();
    public bool IsGoogle { get; set; }
}

public class LoginUserDto
{
    // int for regular accounts, string GUID for Google
    [JsonPropertyName("id")]
    public object? Id { get; set; }
    public string? Username { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? City { get; set; }
}

// ─── PRODUCTS ─────────────────────────────────────────────────────────────────
// API returns: { total, page, pageSize, totalPages, data: [...] }

public class ProductListDto
{
    [JsonPropertyName("data")]
    public List<ProductDto> Items { get; set; } = new();

    [JsonPropertyName("total")]
    public int TotalCount { get; set; }

    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class ProductDto
{
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("category")]
    public string? CategoryName { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>Lowest price (from Prices array or direct Price field)</summary>
    [JsonPropertyName("price")]
    public decimal? LowestPrice { get; set; }

    public decimal? RegularPrice { get; set; }

    /// <summary>Discount percent — calculated from Price vs RegularPrice</summary>
    public decimal? LowestDiscountPercent =>
        LowestPrice.HasValue && RegularPrice.HasValue && RegularPrice > 0 && RegularPrice > LowestPrice
            ? Math.Round((1 - LowestPrice.Value / RegularPrice.Value) * 100, 1)
            : null;

    /// <summary>Photo identifier — API returns photo Name, we use product ID for URL</summary>
    [JsonPropertyName("photo")]
    public string? PhotoName { get; set; }

    public bool HasPhoto => !string.IsNullOrEmpty(PhotoName);

    // The API photo endpoint is /api/product/photo/{id} — requires knowing product Id
    // This is an approximation; admin panel serves photos via /Product/GetPhoto/{id}
    public string PhotoUrl => HasPhoto
        ? $"https://api.napopustu.me/api/product/{Id}/photo/web"
        : "/images/noimage.png";

    public string? SellerName { get; set; }

    /// <summary>Price breakdown per seller</summary>
    public List<SellerPriceDto> Prices { get; set; } = new();

    public bool NaMjeru { get; set; }

    public bool IsAgeRestricted { get; set; }

    public bool HasDiscount => LowestDiscountPercent.HasValue && LowestDiscountPercent > 0;

    public decimal? BestPrice => Prices.Any()
        ? Prices.Min(p => p.Price)
        : LowestPrice;
}

public class SellerPriceDto
{
    public int SellerId { get; set; }
    public string? SellerName { get; set; }
    public decimal Price { get; set; }
    public decimal? RegularPrice { get; set; }
    public bool HasDiscount => RegularPrice.HasValue && RegularPrice > Price;
    public decimal? DiscountPercent => HasDiscount
        ? Math.Round((1 - Price / RegularPrice!.Value) * 100, 0)
        : null;
}

public class ProductSearchItemDto
{
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("price")]
    public decimal? LowestPrice { get; set; }

    [JsonPropertyName("photo")]
    public string? PhotoName { get; set; }
    public bool HasPhoto => !string.IsNullOrEmpty(PhotoName);
}

public class CategoryDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int? ParentId { get; set; }
    public List<CategoryDto> Children { get; set; } = new();
}

// ─── PRODUCT DETAIL ───────────────────────────────────────────────────────────

public class ProductDetailDto
{
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? DisplayName { get; set; }

    public string? Category { get; set; }
    public int? CategoryId { get; set; }
    public string? Manufacturer { get; set; }
    public string? Description { get; set; }
    public decimal? Weight { get; set; }
    public string? WeightType { get; set; }

    public List<ProductPhotoRef> Photos { get; set; } = new();
    public List<DetailSellerPriceDto> Prices { get; set; } = new();
    public List<SimilarProductDto> Similar { get; set; } = new();

    public string FeaturedPhotoUrl => Photos.FirstOrDefault(p => p.Featured == true)?.Name is string name
        ? $"https://api.napopustu.me/api/product/{Id}/photo/web"
        : Photos.Any()
            ? $"https://api.napopustu.me/api/product/{Id}/photo/web"
            : "/images/noimage.png";

    public decimal? LowestPrice => Prices.Any() ? Prices.Min(p => p.Price) : null;
    public bool HasDiscount => Prices.Any(p => p.HasDiscount);
}

public class SimilarProductDto
{
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? DisplayName { get; set; }

    public decimal? Price { get; set; }
    public decimal? RegularPrice { get; set; }
    public decimal SimilarityScore { get; set; }
    public List<SellerPriceDto> Prices { get; set; } = new();

    public string PhotoUrl => $"https://api.napopustu.me/api/product/{Id}/photo/web";
    public bool HasDiscount => RegularPrice.HasValue && RegularPrice > Price;
    public decimal? DiscountPercent => HasDiscount && Price > 0
        ? Math.Round((1 - Price!.Value / RegularPrice!.Value) * 100, 0)
        : null;
}

public class ProductPhotoRef
{
    public string? Name { get; set; }
    public bool? Featured { get; set; }
}

public class DetailSellerPriceDto
{
    public int SellerId { get; set; }
    public string? SellerName { get; set; }
    public decimal Price { get; set; }
    public decimal? RegularPrice { get; set; }
    public decimal? SellerReportDropPercentage { get; set; }
    public DateTime? StartPriceValidity { get; set; }
    public DateTime? EndPriceValidity { get; set; }
    public DateTime? TimeOfInsert { get; set; }

    public bool HasDiscount => RegularPrice.HasValue && RegularPrice > Price;
    public decimal? DiscountPercent => HasDiscount
        ? Math.Round((1 - Price / RegularPrice!.Value) * 100, 0)
        : null;
}

// ─── FRIDGE ───────────────────────────────────────────────────────────────────

public class FridgeItemDto
{
    public int Id { get; set; }

    // API returns productName (matched product) and nazivStavke (raw item name)
    [JsonPropertyName("productName")]
    public string? ProductName { get; set; }

    [JsonPropertyName("nazivStavke")]
    public string? NazivStavke { get; set; }

    public string? Name => ProductName ?? NazivStavke;

    public decimal? Quantity { get; set; }

    [JsonPropertyName("weightType")]
    public string? Unit { get; set; }

    public int? ProductId { get; set; }

    // API returns isMatched (true = linked to product), IsCustom is the inverse
    public bool IsMatched { get; set; }
    public bool IsCustom => !IsMatched;

    public string PhotoUrl => ProductId.HasValue
        ? $"https://api.napopustu.me/api/product/{ProductId}/photo/web"
        : "/images/noimage.png";
}

public class PantryItemDto
{
    public string? Name { get; set; }
    public string? Emoji { get; set; }
    public bool IsChecked { get; set; }
}

// ─── RECIPES ──────────────────────────────────────────────────────────────────

public class RecipeStatusDto
{
    // API returns pointsBalance
    [JsonPropertyName("pointsBalance")]
    public int Points { get; set; }

    public int UsedToday { get; set; }
    public int DailyLimit { get; set; }
    public bool CanGenerate => true; // API doesn't return this; allow by default
}

public class MealSuggestionDto
{
    public int Id { get; set; }
    public int MealId { get; set; }
    public string? Name { get; set; }
    public bool Available { get; set; }

    [JsonPropertyName("missing")]
    public List<string> MissingIngredients { get; set; } = new();

    public List<string> Substitutes { get; set; } = new();
}

public class MealDetailDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? MealType { get; set; }
    public int PrepTimeMinutes { get; set; }
    public string? Description { get; set; }
    public string? Instructions { get; set; }  // JSON array string
    public string? CuisineName { get; set; }
    public List<MealIngredientDto> Ingredients { get; set; } = new();

    // Parse instructions JSON into list
    public List<string> Steps
    {
        get
        {
            if (string.IsNullOrEmpty(Instructions)) return new();
            try { return System.Text.Json.JsonSerializer.Deserialize<List<string>>(Instructions) ?? new(); }
            catch { return new(); }
        }
    }
}

public class MealIngredientDto
{
    public string? Name { get; set; }
    public decimal Amount { get; set; }
    public string? Unit { get; set; }
    public bool IsOptional { get; set; }
}

public class CuisineAvailabilityDto
{
    public List<CuisineOptionDto> Cuisines { get; set; } = new();
}

public class CuisineOptionDto
{
    // API returns cuisineKey, not id
    [JsonPropertyName("cuisineKey")]
    public string? Id { get; set; }

    public int Available { get; set; }
    public int AlmostAvailable { get; set; }
    public int Total { get; set; }

    // Computed label from key
    public string Label => Id switch
    {
        "montenegrin"  => "🏔️ Crnogorska",
        "balkan"       => "🫕 Balkanska",
        "italian"      => "🍝 Italijanska",
        "greek"        => "🫒 Grčka",
        "french"       => "🥐 Francuska",
        "japanese"     => "🍣 Japanska",
        "chinese"      => "🥢 Kineska",
        "indian"       => "🍛 Indijska",
        "thai"         => "🌶️ Tajlandska",
        "mexican"      => "🌮 Meksička",
        "argentinian"  => "🥩 Argentinska",
        "international"=> "🌍 Internacionalna",
        "spain"        => "🥘 Španska",
        "turkish"      => "🧆 Turska",
        "american"     => "🍔 Američka",
        "arabian"      => "🧕 Arapska",
        "german"       => "🥨 Njemačka",
        _              => Id ?? ""
    };

    // Availability indicator like MAUI: 🟢 can make, 🟡 missing 1-2, ○ missing many
    public string AvailDot => Available > 0 ? "🟢" : AlmostAvailable > 0 ? "🟡" : "○";
}

public class SavedRecipeDto
{
    public int Id { get; set; }
    public string? RecipeJson { get; set; }
    public string? Filter { get; set; }
    public DateTime GeneratedAt { get; set; }
}

// ─── SHOPPING / OPTIMIZE ──────────────────────────────────────────────────────

public class SellerDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? LogoUrl { get; set; }
}

public class OptimizeItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string? Name { get; set; }
}

// API returns: { noStoresInRadius, cheapestPerProduct, minStores, singleStore, savingsVsSingleStore, missingProducts }
public class OptimizeResultDto
{
    public bool NoStoresInRadius { get; set; }
    public OptimizeStrategyDto? CheapestPerProduct { get; set; }
    public OptimizeStrategyDto? MinStores { get; set; }
    public SingleStoreDto? SingleStore { get; set; }
    public decimal SavingsVsSingleStore { get; set; }
    public List<int> MissingProducts { get; set; } = new();
}

public class SingleStoreDto
{
    public string? StoreName { get; set; }
    public decimal Total { get; set; }
}

public class OptimizeStrategyDto
{
    public decimal Total { get; set; }
    public int StoreCount { get; set; }
    public List<StoreGroupDto> Stores { get; set; } = new();
}

public class StoreGroupDto
{
    public int SellerId { get; set; }
    public string? SellerName { get; set; }
    public string? Address { get; set; }
    public decimal Subtotal { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public List<OptimizeLineDto> Items { get; set; } = new();
}

public class OptimizeLineDto
{
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Price { get; set; }
}

public class AlternativeProductDto
{
    public int OriginalProductId { get; set; }
    public List<ProductDto> Alternatives { get; set; } = new();
}

public class AlternativeItemDto
{
    public int ProductId { get; set; }
    public string? Name { get; set; }
    public string? Photo { get; set; }
    public decimal? Price { get; set; }
    public decimal SimilarityOcjena { get; set; }
    public string PhotoUrl => $"https://api.napopustu.me/api/product/{ProductId}/photo/web";
}

// ─── FAMILY OPTIMIZE ──────────────────────────────────────────────────────────
// API: POST /api/family/cart/optimize
public class FamilyOptimizeResultDto
{
    public List<FamilyStoreGroupDto> StoreGroups { get; set; } = new();
    public decimal OptimizedTotal { get; set; }
    public decimal SavingsVsSingleStore { get; set; }
    public string? CheapestSingleStore { get; set; }
    public List<int> MissingProducts { get; set; } = new();
    public bool NoStoresInRadius { get; set; }
}

public class FamilyStoreGroupDto
{
    public int SellerId { get; set; }
    public string? SellerName { get; set; }
    public string? Address { get; set; }
    public decimal Subtotal { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public List<FamilyStoreItemDto> Items { get; set; } = new();
}

public class FamilyStoreItemDto
{
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Price { get; set; }
    public decimal TotalQuantity { get; set; }
}

// ─── FAMILY ───────────────────────────────────────────────────────────────────

public class FamilyDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? InviteCode { get; set; }
    public string? OwnerUserId { get; set; }
    public List<FamilyMemberDto> Members { get; set; } = new();
}

public class FamilyMemberDto
{
    public string? UserId { get; set; }
    public string? Name { get; set; }
    public string? Nickname { get; set; }
    public bool IsOwner { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class FamilyCartItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    [JsonPropertyName("price")]
    public decimal? UnitPrice { get; set; }
    public string? AddedByName { get; set; }
    public string? AddedByUserId { get; set; }
    public bool IsMyItem { get; set; }
    public bool NaMjeru { get; set; }
    public string PhotoUrl => ProductId > 0
        ? $"https://api.napopustu.me/api/product/{ProductId}/photo/web"
        : "/images/noimage.png";
}

// ─── USER PROFILE & HEALTH ────────────────────────────────────────────────────
// API returns: { FirstName, LastName, Email, Phone, Address, City, PostalCode }

public class UserProfileDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public string? DateOfBirth { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public bool IsAdult =>
        DateOnly.TryParse(DateOfBirth, out var dob) &&
        dob.AddYears(18) <= DateOnly.FromDateTime(DateTime.Today);
}

// API field names: HasDiabetes, IsVegetarian, IsVegan, IsLactoseIntolerant, IsGlutenIntolerant
public class HealthProfileDto
{
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }

    [JsonPropertyName("isGlutenIntolerant")]
    public bool IsGlutenFree { get; set; }

    [JsonPropertyName("isLactoseIntolerant")]
    public bool IsLactoseFree { get; set; }

    public bool HasDiabetes { get; set; }
    public string? Allergies { get; set; }
    public string? DietaryNotes { get; set; }
}

// ─── POINTS & RECEIPTS ────────────────────────────────────────────────────────
// API returns: { total, history: [{ Points, Source, ReferenceId?, CreatedAt }] }

public class PointsDto
{
    [JsonPropertyName("total")]
    public int Balance { get; set; }

    [JsonPropertyName("history")]
    public List<PointsTransactionDto> Transactions { get; set; } = new();
}

public class PointsTransactionDto
{
    public int Points { get; set; }
    public string? Source { get; set; }
    public int? ReferenceId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Convenience mapping
    public int Amount => Points;
    public string? Description => Source;
}

// API returns: { Id, Iic, SellerName, ItemCount, TotalAmount, ScannedAt }
public class ReceiptDto
{
    public int Id { get; set; }
    public string? Iic { get; set; }
    public string? SellerName { get; set; }
    public int ItemCount { get; set; }
    public decimal? TotalAmount { get; set; }

    [JsonPropertyName("scannedAt")]
    public DateTime PurchaseDate { get; set; }

    public int? PointsEarned { get; set; }
}

// API receipt items endpoint returns wrapper object with Items array
// Items have: { Naziv, CijenaPoKomadu, CijenaUkupno, Kolicina, JedinicaMjere, IsMatched }
public class ReceiptDetailDto
{
    public string? Iic { get; set; }
    public string? SellerName { get; set; }
    public DateTime ScannedAt { get; set; }
    public int ItemCount { get; set; }
    public decimal TotalAmount { get; set; }
    public List<ReceiptItemDto> Items { get; set; } = new();
}

public class UserCartItemDto
{
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public bool NaMjeru { get; set; }
    public decimal Price { get; set; }
}

public class ReceiptItemDto
{
    [JsonPropertyName("naziv")]
    public string? Name { get; set; }

    [JsonPropertyName("cijenaPoKomadu")]
    public decimal UnitPrice { get; set; }

    [JsonPropertyName("cijenaUkupno")]
    public decimal TotalPrice { get; set; }

    [JsonPropertyName("kolicina")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("jedinicaMjere")]
    public string? Unit { get; set; }

    public bool IsMatched { get; set; }
    public int? ProductId { get; set; }
    public string? ProductDisplayName { get; set; }
}
