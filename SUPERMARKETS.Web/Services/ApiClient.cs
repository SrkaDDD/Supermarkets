using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SUPERMARKETS.Web.Models.Dto;

namespace SUPERMARKETS.Web.Services;

/// <summary>
/// HTTP client wrapper for the NaPoPustu API (api.napopustu.me).
/// Registered as Scoped — reads JWT from session per request.
/// </summary>
public class ApiClient
{
    private readonly IHttpClientFactory _factory;
    private readonly IHttpContextAccessor _ctx;
    private readonly string _baseUrl;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ApiClient(IHttpClientFactory factory, IHttpContextAccessor ctx, IConfiguration config)
    {
        _factory = factory;
        _ctx = ctx;
        _baseUrl = config["Api:BaseUrl"] ?? "https://api.napopustu.me";
    }

    // ─── Core helpers ────────────────────────────────────────────────────────

    private HttpClient CreateClient()
    {
        var client = _factory.CreateClient("api");
        client.BaseAddress = new Uri(_baseUrl);

        // Try session first (fast path); fall back to cookie claim if session was lost (server restart)
        var token = _ctx.HttpContext?.Session.GetString("jwt");
        if (string.IsNullOrEmpty(token))
            token = _ctx.HttpContext?.User.FindFirst("api_jwt")?.Value;

        // Refresh session so subsequent requests in same browser session don't need the claim fallback
        if (!string.IsNullOrEmpty(token) && string.IsNullOrEmpty(_ctx.HttpContext?.Session.GetString("jwt")))
            _ctx.HttpContext?.Session.SetString("jwt", token);

        if (!string.IsNullOrEmpty(token))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<T?> Read<T>(HttpResponseMessage resp)
    {
        if (!resp.IsSuccessStatusCode) return default;
        var json = await resp.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, _json); }
        catch { return default; }
    }

    private StringContent Json(object obj) =>
        new(JsonSerializer.Serialize(obj, _json), Encoding.UTF8, "application/json");

    // ─── AUTH ─────────────────────────────────────────────────────────────────

    public async Task<LoginResponseDto?> LoginAsync(string email, string password)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/auth/login", Json(new { email, password }));
        return await Read<LoginResponseDto>(resp);
    }

    public async Task<LoginResponseDto?> RegisterAsync(string email, string password, string name)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/auth/register", Json(new { email, password, name }));
        return await Read<LoginResponseDto>(resp);
    }

    public async Task<LoginResponseDto?> GoogleLoginAsync(string idToken)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/auth/google/web", Json(new { idToken }));
        return await Read<LoginResponseDto>(resp);
    }

    // ─── PRODUCTS ─────────────────────────────────────────────────────────────

    public async Task<ProductListDto?> GetProductsAsync(
        int page = 1, int pageSize = 24, int? categoryId = null, bool discountOnly = false,
        string? q = null, int? minDiscount = null, int? maxDiscount = null)
    {
        using var c = CreateClient();
        var url = $"/api/product?page={page}&pageSize={pageSize}";
        if (categoryId.HasValue) url += $"&categoryId={categoryId}";
        if (discountOnly) url += "&discountOnly=true";
        if (!string.IsNullOrWhiteSpace(q)) url += $"&q={Uri.EscapeDataString(q)}";
        if (minDiscount.HasValue) url += $"&minDiscount={minDiscount}";
        if (maxDiscount.HasValue) url += $"&maxDiscount={maxDiscount}";
        var resp = await c.GetAsync(url);
        return await Read<ProductListDto>(resp);
    }

    public async Task<ProductListDto?> SearchProductsAsync(string q, int page = 1, int pageSize = 24)
    {
        using var c = CreateClient();
        var resp = await c.GetAsync($"/api/product/search?q={Uri.EscapeDataString(q)}&page={page}&pageSize={pageSize}");
        return await Read<ProductListDto>(resp);
    }

    public async Task<ProductListDto?> GetDiscountsAsync(int page = 1, int pageSize = 24)
    {
        using var c = CreateClient();
        var resp = await c.GetAsync($"/api/product/discounts?page={page}&pageSize={pageSize}");
        return await Read<ProductListDto>(resp);
    }

    public async Task<ProductDetailDto?> GetProductAsync(int id)
    {
        using var c = CreateClient();
        var detailTask = c.GetAsync($"/api/product/{id}");
        var similarTask = c.GetAsync($"/api/product/{id}/similar");
        await Task.WhenAll(detailTask, similarTask);

        var product = await Read<ProductDetailDto>(await detailTask);
        if (product == null) return null;

        var similar = await Read<List<SimilarProductDto>>(await similarTask);
        if (similar != null) product.Similar = similar;

        return product;
    }

    public async Task<List<CategoryDto>?> GetCategoriesAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/category");
        return await Read<List<CategoryDto>>(resp);
    }

    // ─── FRIDGE ───────────────────────────────────────────────────────────────

    public async Task<List<FridgeItemDto>?> GetFridgeAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/fridge");
        return await Read<List<FridgeItemDto>>(resp);
    }

    public async Task<bool> AddFridgeByProductIdAsync(int productId, decimal quantity = 1)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/add", Json(new { productId, quantity }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> AddCustomFridgeItemAsync(string name, decimal quantity = 1, string? unit = null)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/add-custom", Json(new { name, quantity, unit }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> RemoveFromFridgeAsync(int id)
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync($"/api/fridge/{id}");
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateFridgeQuantityAsync(int id, decimal quantity)
    {
        using var c = CreateClient();
        var resp = await c.PatchAsync($"/api/fridge/{id}/quantity", Json(new { quantity }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> ClearFridgeAsync()
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync("/api/fridge/clear");
        return resp.IsSuccessStatusCode;
    }

    public async Task<List<ProductSearchItemDto>?> FridgeSearchAsync(string q)
    {
        using var c = CreateClient();
        var resp = await c.GetAsync($"/api/product/fridge-search?q={Uri.EscapeDataString(q)}");
        return await Read<List<ProductSearchItemDto>>(resp);
    }

    public async Task<List<PantryItemDto>?> GetPantryAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/fridge/pantry");
        return await Read<List<PantryItemDto>>(resp);
    }

    public async Task<bool> SavePantryAsync(List<string> checkedItems)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/pantry", Json(new { checkedItems }));
        return resp.IsSuccessStatusCode;
    }

    // ─── RECIPES ──────────────────────────────────────────────────────────────

    public async Task<RecipeStatusDto?> GetRecipeStatusAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/fridge/recipe-status");
        return await Read<RecipeStatusDto>(resp);
    }

    public async Task<List<MealSuggestionDto>?> SuggestMealsAsync(
        string mealType, string? cuisine = null, string? dietary = null)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/suggest",
            Json(new { mealType, cuisine, dietary }));
        // API returns { suggestions: [...] } wrapper
        var wrapper = await Read<SuggestWrapper>(resp);
        return wrapper?.Suggestions;
    }

    private class SuggestWrapper
    {
        public List<MealSuggestionDto> Suggestions { get; set; } = new();
    }

    public async Task<CuisineAvailabilityDto?> GetCuisineAvailabilityAsync(string mealType)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/cuisine-availability", Json(new { mealType }));
        return await Read<CuisineAvailabilityDto>(resp);
    }

    public async Task<MealDetailDto?> GetMealAsync(int mealId)
    {
        using var c = CreateClient();
        var resp = await c.GetAsync($"/api/meal/{mealId}");
        return await Read<MealDetailDto>(resp);
    }

    /// <summary>Calls recipe-stream endpoint and parses SSE chunks into full text.</summary>
    public async Task<string?> StreamRecipeAsync(
        string mealType, string suggestion, string? cuisine = null, string? dietary = null, string? addOn = null)
    {
        using var c = CreateClient();
        // API expects mealName (not suggestion)
        var body = Json(new { mealType, mealName = suggestion, cuisine, dietary, addOn });
        var resp = await c.PostAsync("/api/fridge/recipe-stream", body);
        if (!resp.IsSuccessStatusCode) return null;

        var raw = await resp.Content.ReadAsStringAsync();

        // Parse SSE format: lines like  data: "chunk text"
        var sb = new System.Text.StringBuilder();
        foreach (var line in raw.Split('\n'))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("data: ")) continue;
            var jsonChunk = trimmed.Substring(6).Trim();
            if (string.IsNullOrEmpty(jsonChunk)) continue;
            try
            {
                var text = System.Text.Json.JsonSerializer.Deserialize<string>(jsonChunk, _json);
                if (text != null) sb.Append(text);
            }
            catch { }
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }

    public async Task<bool> SaveRecipeAsync(string recipeName, string recipeText)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/fridge/save-recipe", Json(new { recipeName, recipeText }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<List<SavedRecipeDto>?> GetSavedRecipesAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/fridge/saved-recipes");
        var wrapper = await Read<SavedRecipesWrapper>(resp);
        return wrapper?.Recipes;
    }

    private class SavedRecipesWrapper
    {
        public List<SavedRecipeDto> Recipes { get; set; } = new();
    }

    // ─── SHOPPING / OPTIMIZE ──────────────────────────────────────────────────

    public async Task<List<SellerDto>?> GetSellersAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/shopping/sellers");
        return await Read<List<SellerDto>>(resp);
    }

    public async Task<OptimizeResultDto?> OptimizeAsync(
        List<OptimizeItemRequest> items, double? lat = null, double? lon = null, double radiusKm = 10)
    {
        using var c = CreateClient();
        var productIds = items.Select(i => i.ProductId).ToList();
        var resp = await c.PostAsync("/api/shopping/optimize",
            Json(new { productIds, latitude = lat, longitude = lon, radiusKm }));
        return await Read<OptimizeResultDto>(resp);
    }

    public async Task<Dictionary<int, List<AlternativeItemDto>>?> GetAlternativesAsync(List<int> productIds)
    {
        using var c = CreateClient();
        var query = string.Join("&", productIds.Select(id => $"productIds={id}"));
        var resp = await c.GetAsync($"/api/shopping/alternatives?{query}");
        return await Read<Dictionary<int, List<AlternativeItemDto>>>(resp);
    }

    // ─── FAMILY ───────────────────────────────────────────────────────────────

    public async Task<FamilyDto?> GetMyFamilyAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/family/my");
        return await Read<FamilyDto>(resp);
    }

    public async Task<FamilyDto?> CreateFamilyAsync(string name)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/family/create", Json(new { name }));
        return await Read<FamilyDto>(resp);
    }

    public async Task<FamilyDto?> JoinFamilyAsync(string inviteCode)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync($"/api/family/join/{Uri.EscapeDataString(inviteCode)}", new StringContent(""));
        return await Read<FamilyDto>(resp);
    }

    public async Task<bool> LeaveFamilyAsync()
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync("/api/family/leave");
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> DisbandFamilyAsync()
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync("/api/family/disband");
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> KickMemberAsync(string userId)
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync($"/api/family/kick/{userId}");
        return resp.IsSuccessStatusCode;
    }

    public async Task<string?> RefreshInviteCodeAsync()
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/family/refresh-code", new StringContent(""));
        if (!resp.IsSuccessStatusCode) return null;
        var dto = await Read<FamilyDto>(resp);
        return dto?.InviteCode;
    }

    public async Task<bool> SetNicknameAsync(string nickname)
    {
        using var c = CreateClient();
        var resp = await c.PatchAsync("/api/family/nickname", Json(new { nickname }));
        return resp.IsSuccessStatusCode;
    }

    // ─── USER CART ────────────────────────────────────────────────────────────

    public async Task<List<UserCartItemDto>?> GetUserCartAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/usercart");
        return await Read<List<UserCartItemDto>>(resp);
    }

    public async Task<bool> UpsertUserCartItemAsync(int productId, string productName, decimal quantity, bool naMjeru)
    {
        using var c = CreateClient();
        var resp = await c.PutAsync("/api/usercart", Json(new { productId, productName, quantity, naMjeru }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteUserCartItemAsync(int productId)
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync($"/api/usercart/{productId}");
        return resp.IsSuccessStatusCode;
    }

    // ─── FAMILY CART ──────────────────────────────────────────────────────────

    public async Task<List<FamilyCartItemDto>?> GetFamilyCartAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/family/cart");
        // API returns { GroupId, Total, Items: [...] }
        var wrapper = await Read<FamilyCartWrapper>(resp);
        return wrapper?.Items;
    }

    private class FamilyCartWrapper
    {
        public List<FamilyCartItemDto> Items { get; set; } = new();
    }

    public async Task<bool> AddToFamilyCartAsync(int productId, int quantity = 1)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/family/cart/add", Json(new { productId, quantity }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> RemoveFamilyCartItemAsync(int itemId)
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync($"/api/family/cart/{itemId}");
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateFamilyCartQtyAsync(int itemId, int qty)
    {
        using var c = CreateClient();
        var resp = await c.PutAsync($"/api/family/cart/{itemId}/qty", Json(new { quantity = qty }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<FamilyOptimizeResultDto?> OptimizeFamilyCartAsync(
        double? lat = null, double? lon = null, double radiusKm = 10)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/family/cart/optimize", Json(new { lat, lon, radiusKm }));
        return await Read<FamilyOptimizeResultDto>(resp);
    }

    public async Task<bool> ClearMyFamilyCartItemsAsync()
    {
        using var c = CreateClient();
        var resp = await c.DeleteAsync("/api/family/cart/clear-mine");
        return resp.IsSuccessStatusCode;
    }

    // ─── USER PROFILE & HEALTH ────────────────────────────────────────────────

    public async Task<UserProfileDto?> GetProfileAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/user/profile");
        return await Read<UserProfileDto>(resp);
    }

    public async Task<bool> UpdateProfileAsync(UserProfileDto profile)
    {
        using var c = CreateClient();
        var resp = await c.PutAsync("/api/user/profile", Json(profile));
        return resp.IsSuccessStatusCode;
    }

    public async Task<HealthProfileDto?> GetHealthAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/user/health");
        return await Read<HealthProfileDto>(resp);
    }

    public async Task<bool> UpdateHealthAsync(HealthProfileDto health)
    {
        using var c = CreateClient();
        var resp = await c.PutAsync("/api/user/health", Json(health));
        return resp.IsSuccessStatusCode;
    }

    // ─── POINTS & RECEIPTS ────────────────────────────────────────────────────

    public async Task<PointsDto?> GetPointsAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/user/points");
        return await Read<PointsDto>(resp);
    }

    public async Task<bool> DeductPointsAsync(int amount, string reason)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync("/api/user/deduct-points", Json(new { amount, reason }));
        return resp.IsSuccessStatusCode;
    }

    public async Task<List<ReceiptDto>?> GetReceiptsAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/user/receipts");
        return await Read<List<ReceiptDto>>(resp);
    }

    public async Task<List<ReceiptItemDto>?> GetReceiptItemsAsync(string iic)
    {
        using var c = CreateClient();
        var resp = await c.GetAsync($"/api/user/receipts/{iic}/items");
        var detail = await Read<ReceiptDetailDto>(resp);
        return detail?.Items;
    }

    // Favorites
    public async Task<List<int>?> GetFavoriteIdsAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/favorite/ids");
        return await Read<List<int>>(resp);
    }

    public async Task<List<ProductDto>?> GetFavoritesAsync()
    {
        using var c = CreateClient();
        var resp = await c.GetAsync("/api/favorite");
        return await Read<List<ProductDto>>(resp);
    }

    public async Task<bool?> ToggleFavoriteAsync(int productId)
    {
        using var c = CreateClient();
        var resp = await c.PostAsync($"/api/favorite/{productId}", null);
        if (!resp.IsSuccessStatusCode) return null;
        var data = await Read<FavoriteToggleResult>(resp);
        return data?.IsFavorite;
    }

    private class FavoriteToggleResult
    {
        public bool IsFavorite { get; set; }
    }
}
