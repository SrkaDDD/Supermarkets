using System.Text.Json.Serialization;

namespace SUPERMARKETS.Admin.Models.Dto;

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
        ? $"https://api.napopustu.me/api/product/image/{Id}"
        : "/img/no-product.png";

    public string? SellerName { get; set; }

    /// <summary>Price breakdown per seller</summary>
    public List<SellerPriceDto> Prices { get; set; } = new();

    public bool HasDiscount => LowestDiscountPercent.HasValue && LowestDiscountPercent > 0;

    public decimal? BestPrice => Prices.Any()
        ? Prices.Min(p => p.Price)
        : LowestPrice;
}

public class SellerPriceDto
{
    public int SellerId { get; set; }
    public decimal Price { get; set; }
    public decimal? RegularPrice { get; set; }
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

// ─── FRIDGE ───────────────────────────────────────────────────────────────────

public class FridgeItemDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public decimal Quantity { get; set; }
    public string? Unit { get; set; }
    public int? ProductId { get; set; }
    public bool IsCustom { get; set; }
    public int? PhotoId { get; set; }

    public string PhotoUrl => PhotoId.HasValue
        ? $"https://api.napopustu.me/api/product/photo/{PhotoId}"
        : "/img/no-product.png";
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
    public int Points { get; set; }
    public int UsedToday { get; set; }
    public int DailyLimit { get; set; }
    public bool CanGenerate { get; set; }
}

public class MealSuggestionDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public List<string> AvailableIngredients { get; set; } = new();
    public List<string> MissingIngredients { get; set; } = new();
}

public class CuisineAvailabilityDto
{
    public List<CuisineOptionDto> Cuisines { get; set; } = new();
}

public class CuisineOptionDto
{
    public string? Id { get; set; }
    public string? Label { get; set; }
    public int MatchScore { get; set; }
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

// API returns: { noStoresInRadius?, cheapestPerProduct, minStores, singleStore }
public class OptimizeResultDto
{
    public bool NoStoresInRadius { get; set; }
    public OptimizeStrategyDto? CheapestPerProduct { get; set; }
    public OptimizeStrategyDto? MinStores { get; set; }

    [JsonPropertyName("singleStore")]
    public OptimizeStrategyDto? SingleBestStore { get; set; }

    public decimal SavingsVsSingleStore { get; set; }
    public List<int> MissingProducts { get; set; } = new();
}

public class OptimizeStrategyDto
{
    public string? Label { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal? SavingsVsCheapest { get; set; }

    [JsonPropertyName("stores")]
    public List<StoreGroupDto> StoreGroups { get; set; } = new();
}

public class StoreGroupDto
{
    public string? StoreName { get; set; }
    public string? StoreAddress { get; set; }
    public decimal GroupTotal { get; set; }

    [JsonPropertyName("items")]
    public List<OptimizeLineDto> Items { get; set; } = new();
}

public class OptimizeLineDto
{
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal? DiscountPercent { get; set; }
}

public class AlternativeProductDto
{
    public int OriginalProductId { get; set; }
    public List<ProductDto> Alternatives { get; set; } = new();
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
    public int Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public string? AddedByName { get; set; }
    public string? AddedByUserId { get; set; }
    public bool IsMyItem { get; set; }
    public int? PhotoId { get; set; }

    public string PhotoUrl => PhotoId.HasValue
        ? $"https://api.napopustu.me/api/product/photo/{PhotoId}"
        : "/img/no-product.png";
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

    public string FullName => $"{FirstName} {LastName}".Trim();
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
