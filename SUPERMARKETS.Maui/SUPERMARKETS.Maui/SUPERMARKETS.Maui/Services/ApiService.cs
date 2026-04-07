using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SUPERMARKETS.Maui.Services
{
    public class ApiService
    {
        private readonly HttpClient _http;
        private const string BaseUrl = "https://api.napopustu.me";
        public ApiService()
        {
            // BreadcrumbHandler automatski bilježi svaki API poziv (URL + metodu)
            // bez potrebe da se modifikuje svaka pojedinačna metoda.
            _http = new HttpClient(new BreadcrumbHandler())
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };

            // Automatski učitaj token pri pokretanju
            Task.Run(async () =>
            {
                var token = await SecureStorage.GetAsync("jwt_token");
                if (!string.IsNullOrEmpty(token))
                    SetToken(token);
            });
        }

        public void SetToken(string token)
        {
            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        // Auth
        public async Task<LoginResponse?> LoginAsync(string email, string password)
        {
            var body = new { email, password };
            var response = await _http.PostAsJsonAsync("/api/auth/login", body);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<LoginResponse>();
        }

        public async Task<RegisterResponse> RegisterAsync(
            string firstName, string lastName,
            string username, string email, string password)
        {
            var body = new { firstName, lastName, username, email, password };
            var response = await _http.PostAsJsonAsync("/api/auth/register", body);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return new RegisterResponse { Error = error.Trim('"') };
            }
            var result = await response.Content
                .ReadFromJsonAsync<RegisterResponse>(new JsonSerializerOptions
                    { PropertyNameCaseInsensitive = true });
            return result ?? new RegisterResponse { Error = "Nepoznata greška." };
        }

        public async Task ResendConfirmationAsync(string email)
        {
            await _http.PostAsJsonAsync("/api/auth/resend-confirmation", new { email });
        }

        // Proizvodi
        public async Task<ProductListResponse?> GetProductsAsync(
                     int page = 1,
                     int? categoryId = null,
                     int? minDiscount = null,
                     int? maxDiscount = null)
        {
            var url = $"api/product?page={page}&pageSize=24";
            if (categoryId.HasValue) url += $"&categoryId={categoryId}";
            if (minDiscount.HasValue) url += $"&minDiscount={minDiscount}";
            if (maxDiscount.HasValue) url += $"&maxDiscount={maxDiscount}";
            return await _http.GetFromJsonAsync<ProductListResponse>(url);
        }

        public async Task<ProductListResponse?> SearchProductsAsync(
            string query, int page = 1)
        {
            var url = $"/api/product/search?q={Uri.EscapeDataString(query)}&page={page}";
            return await _http.GetFromJsonAsync<ProductListResponse>(url);
        }

        public async Task<ProductListResponse?> GetDiscountsAsync(int page = 1)
        {
            return await _http.GetFromJsonAsync<ProductListResponse>(
                $"/api/product/discounts?page={page}");
        }

        // Kategorije
        public async Task<List<Category>?> GetCategoriesAsync()
        {
            return await _http.GetFromJsonAsync<List<Category>>("/api/category");
        }

        // Frižider
        public async Task<List<FridgeItem>?> GetFridgeAsync()
        {
            return await _http.GetFromJsonAsync<List<FridgeItem>>("/api/fridge");
        }

        public async Task RemoveFromFridgeAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/fridge/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorized();
                return;
            }
            response.EnsureSuccessStatusCode();
        }

        public async Task ClearFridgeAsync()
        {
            var response = await _http.DeleteAsync("api/fridge/clear");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorized();
                return;
            }
            response.EnsureSuccessStatusCode();
        }

        public async Task UpdateFridgeQuantityAsync(int id, decimal quantity)
        {
            var response = await _http.PatchAsJsonAsync(
                $"api/fridge/{id}/quantity", new { quantity });

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorized();
                return;
            }
            response.EnsureSuccessStatusCode();
        }




        public async Task<Dictionary<int, List<AlternativeProduct>>?> GetAlternativesAsync(List<int> productIds)
        {
            var query = string.Join("&", productIds.Select(id => $"productIds={id}"));
            var response = await _http.GetAsync($"api/shopping/alternatives?{query}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content
                .ReadFromJsonAsync<Dictionary<int, List<AlternativeProduct>>>();
        }

        public async Task<LoginResponse?> GoogleLoginAsync(string code)
        {
            var body = new { code };
            var response = await _http.PostAsJsonAsync("/api/auth/google", body);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<LoginResponse>();
        }

        public async Task<LoginResponse?> AppleLoginAsync(string identityToken, string? email, string? givenName, string? familyName)
        {
            var body = new { identityToken, email, givenName, familyName };
            var response = await _http.PostAsJsonAsync("/api/auth/apple", body);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<LoginResponse>();
        }

        public async Task<bool> DeleteAccountAsync()
        {
            var response = await _http.DeleteAsync("/api/user/me");
            return response.IsSuccessStatusCode;
        }

        public class AlternativeProduct
        {
            public int ProductId { get; set; }
            public string? Name { get; set; }
            public string? Photo { get; set; }
            public decimal? Price { get; set; }
            public bool NaMjeru { get; set; }
            public decimal? PricePer1000 { get; set; }
            public string? PackageUnit { get; set; }
            public decimal SimilarityOcjena { get; set; }
        }

        public class OptimizeResponse
        {
            public OptimizeResult? CheapestPerProduct { get; set; }
            public OptimizeResult? MinStores { get; set; }
            public SingleStoreResult? SingleStore { get; set; }
            public decimal SavingsVsSingleStore { get; set; }
            public string? SavingsBaselineName { get; set; }
            public List<int> MissingProducts { get; set; } = new();
            public bool NoStoresInRadius { get; set; }
        }

        public class OptimizeResult
        {
            public List<StoreGroup> Stores { get; set; } = new();
            public decimal Total { get; set; }
            public int StoreCount { get; set; }
        }

        public class StoreGroup
        {
            public int SellerId { get; set; }      // ← dodaj ovo
            public string SellerName { get; set; } = null!;
            public List<StoreItem> Items { get; set; } = new();
            public decimal Subtotal { get; set; }
            public double? Latitude { get; set; }
            public double? Longitude { get; set; }
            public string? Address { get; set; }
        }

        public class StoreItem
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; } = null!;
            public decimal Price { get; set; }
        }

        public class SingleStoreResult
        {
            public string? StoreName { get; set; }
            public decimal Total { get; set; }
        }


        // Dodaj ove modele i metode u ApiService.cs

        public class ReceiptResult
        {
            public string? NazivProdavnice { get; set; }
            public string? Datum { get; set; }
            public string? PoslovnaJedinica { get; set; } // ← dodaj
            public List<ReceiptItemDto> Stavke { get; set; } = new();
        }

        public class ReceiptItemDto
        {
            public string? Naziv { get; set; }
            public decimal CijenaPoKomadu { get; set; }
            public decimal CijenaUkupno { get; set; }
            public decimal Kolicina { get; set; }
            public string? JedinicaMjere { get; set; }
            public decimal? RegularnaCijena { get; set; }
            // Popust — uklonjen, računamo ga na API strani iz HTML-a
        }

        public class ConfirmReceiptRequest
        {
            public string? NazivProdavnice { get; set; }
            public string? Iic { get; set; }
            public string? PoslovnaJedinica { get; set; }
            public string? Datum { get; set; } // datum kupovine sa računa
            public List<ReceiptItemDto> Stavke { get; set; } = new();
        }


        public class EdibleCheckResult2
        {
            public string Naziv { get; set; } = "";
            public bool IsEdible { get; set; }
            public string Source { get; set; } = "";
        }






        public async Task<ReceiptResult?> ParseReceiptAsync(string html)
        {
            var response = await _http.PostAsJsonAsync("api/receipt/parse",
                new { Html = html });
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<ReceiptResult>();
        }

        public async Task<int> ConfirmReceiptAsync(ConfirmReceiptRequest request)
        {
            var response = await _http.PostAsJsonAsync("api/receipt/confirm", request);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                throw new Exception($"Status: {response.StatusCode}, Body: {body}");
            }

            try
            {
                var json = await response.Content
                    .ReadFromJsonAsync<System.Text.Json.JsonElement>();
                if (json.TryGetProperty("pointsEarned", out var pe))
                    return pe.GetInt32();
            }
            catch { }
            return 0;
        }



        // Chef - recipe status
        public async Task<RecipeStatusResponse?> GetRecipeStatusAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/fridge/recipe-status");
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    await HandleUnauthorized();
                    return null;
                }
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<RecipeStatusResponse>();
            }
            catch { return null; }
        }

        // Chef - generate recipes
        public async Task<RecipeGenerationResponse?> GenerateRecipesAsync(
            string? mealType, string? cuisine, string? dietary)
        {
            try
            {
                var query = new List<string>();
                if (!string.IsNullOrEmpty(mealType)) query.Add($"mealType={Uri.EscapeDataString(mealType)}");
                if (!string.IsNullOrEmpty(cuisine)) query.Add($"cuisine={Uri.EscapeDataString(cuisine)}");
                if (!string.IsNullOrEmpty(dietary)) query.Add($"dietary={Uri.EscapeDataString(dietary)}");
                var qs = query.Count > 0 ? "?" + string.Join("&", query) : "";

                var response = await _http.GetAsync($"api/fridge/recipes{qs}");

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    await HandleUnauthorized();
                    return null;
                }

                if (response.StatusCode == System.Net.HttpStatusCode.PaymentRequired)
                    return new RecipeGenerationResponse { IsPremiumRequired = true };

                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync();
                var root = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(json);

                var result = new RecipeGenerationResponse();

                if (root.TryGetProperty("usageInfo", out var usageEl))
                {
                    result.UsageInfo = new RecipeUsageInfo
                    {
                        UsedCount = usageEl.TryGetProperty("usedCount", out var uc) ? uc.GetInt32() : 0,
                        FreeLimit = usageEl.TryGetProperty("freeLimit", out var fl) ? fl.GetInt32() : 3
                    };
                }

                if (root.TryGetProperty("recipes", out var recipesEl) &&
                    recipesEl.TryGetProperty("recipes", out var recipeArr))
                {
                    result.Recipes = new List<RecipeViewModel>();
                    foreach (var r in recipeArr.EnumerateArray())
                    {
                        var vm = new RecipeViewModel
                        {
                            Name = r.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                            PrepTime = r.TryGetProperty("prepTime", out var pt) ? pt.GetString() ?? "" : "",
                            CookTime = r.TryGetProperty("cookTime", out var ct) ? ct.GetString() ?? "" : "",
                            Difficulty = r.TryGetProperty("difficulty", out var d) ? d.GetString() ?? "" : "",
                            Calories = r.TryGetProperty("calories", out var cal) ? cal.GetString() ?? "" : "",
                            Tip = r.TryGetProperty("tip", out var tip) ? tip.GetString() ?? "" : ""
                        };

                        if (r.TryGetProperty("ingredients", out var ingArr))
                            vm.Ingredients = ingArr.EnumerateArray().Select(i => i.GetString() ?? "").ToList();
                        if (r.TryGetProperty("steps", out var stepsArr))
                            vm.Steps = stepsArr.EnumerateArray().Select(s => s.GetString() ?? "").ToList();
                        if (r.TryGetProperty("missingIngredients", out var missArr))
                            vm.MissingIngredients = missArr.EnumerateArray()
                                .Select(m => m.GetString() ?? "")
                                .Where(m => !string.IsNullOrEmpty(m))
                                .ToList();

                        result.Recipes.Add(vm);
                    }
                }

                return result;
            }
            catch { return null; }
        }

        // Fridge search - za dodavanje po imenu s prepoznavanjem jedinice
        public async Task<List<FridgeSearchItem>?> FridgeSearchAsync(string q)
        {
            try
            {
                var response = await _http.GetAsync($"api/product/fridge-search?q={Uri.EscapeDataString(q)}");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<List<FridgeSearchItem>>();
            }
            catch { return null; }
        }

        // Dodaj poznati proizvod iz baze u frižider (po ProductId)
        public async Task AddFridgeByProductIdAsync(int productId, decimal quantity, string? weightType = null)
        {
            var response = await _http.PostAsJsonAsync("api/fridge/add",
                new { productId, quantity, weightType });

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorized();
                return;
            }
            response.EnsureSuccessStatusCode();
        }

        // Chef - add custom fridge item
        public async Task<bool> AddCustomFridgeItemAsync(string naziv, decimal quantity = 1, string? weightType = null)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/fridge/add-custom",
                    new { nazivStavke = naziv, quantity, weightType });

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    await HandleUnauthorized();
                    return false;
                }
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public async Task<List<EdibleCheckResult2>> CheckEdibleFromDbAsync(List<string> names)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/fridge/check-edible",
                    new { Nazivi = names });

                if (!response.IsSuccessStatusCode)
                    return names.Select(n => new EdibleCheckResult2 { Naziv = n, IsEdible = true }).ToList();

                var result = await response.Content
                    .ReadFromJsonAsync<List<EdibleCheckResult2>>();

                return result ?? names.Select(n => new EdibleCheckResult2 { Naziv = n, IsEdible = true }).ToList();
            }
            catch
            {
                // Fallback — sve true ako API ne odgovori
                return names.Select(n => new EdibleCheckResult2 { Naziv = n, IsEdible = true }).ToList();
            }
        }


        

        /// <summary>
        /// Šalje crash logove sa prethodne sesije na server.
        /// Vraća true ako je upload uspio (da bi se lokalni fajl mogao obrisati).
        /// </summary>
        public async Task<bool> UploadCrashLogsAsync(List<CrashEntry> entries)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("/api/crashlog", entries);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false; // nema interneta ili server nije dostupan — pokušaj opet sljedeći put
            }
        }

        private async Task HandleUnauthorized()
        {
            SecureStorage.Remove("jwt_token");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.GoToAsync("//login");
            });
        }

        public async Task AddToFridgeAsync(AddToFridgeRequest request)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await HandleUnauthorized();
                return;
            }
            SetToken(token); // ← umjesto _api.SetToken(token)

            var response = await _http.PostAsJsonAsync("api/fridge/add-from-scan", request);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorized();
                return;
            }
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Greška: {response.StatusCode} - {error}");
            }
        }

        





        // ── User profile / health / points / receipts ───────────────────────

        private async Task EnsureTokenAsync()
        {
            if (_http.DefaultRequestHeaders.Authorization == null)
            {
                var token = await SecureStorage.GetAsync("jwt_token");
                if (!string.IsNullOrEmpty(token))
                    SetToken(token);
            }
        }

        public async Task<UserProfileDto?> GetProfileAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/user/profile");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<UserProfileDto>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<bool> UpdateProfileAsync(UserProfileDto dto)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PutAsJsonAsync("api/user/profile", dto);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public async Task<UserHealthDto?> GetHealthAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/user/health");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<UserHealthDto>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<bool> UpdateHealthAsync(UserHealthDto dto)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PutAsJsonAsync("api/user/health", dto);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public async Task<UserPointsResponse?> GetPointsAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/user/points");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<UserPointsResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<MealSuggestionsResponse?> SuggestMealsAsync(
            string? mealType, string? cuisine, string? dietary, UserHealthDto? health)
        {
            try
            {
                await EnsureTokenAsync();
                var body = new
                {
                    mealType, cuisine, dietary,
                    health = health == null ? null : new
                    {
                        health.HasDiabetes, health.IsVegetarian, health.IsVegan,
                        health.IsLactoseIntolerant, health.IsGlutenIntolerant, health.Allergies
                    }
                };
                var response = await _http.PostAsJsonAsync("api/fridge/suggest", body);
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<MealSuggestionsResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<MealDetailResponse?> GetMealAsync(int mealId)
        {
            try
            {
                return await _http.GetFromJsonAsync<MealDetailResponse>(
                    $"api/meal/{mealId}",
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<PantryResponse?> GetPantryAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/fridge/pantry");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<PantryResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<bool> SavePantryAsync(List<string> checkedKeys)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PostAsJsonAsync("api/fridge/pantry", new { checkedKeys });
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        // Oduzmi poene — vraća (success, newTotal, message)
        public async Task<(bool Success, int NewTotal, string Message)> DeductPointsAsync(int amount, string reason)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PostAsJsonAsync("api/user/deduct-points", new { amount, reason });
                var json = await response.Content.ReadFromJsonAsync<JsonElement>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (!response.IsSuccessStatusCode)
                {
                    var msg = json.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "Nedovoljno poena.";
                    return (false, 0, msg);
                }
                var newTotal = json.TryGetProperty("newTotal", out var nt) ? nt.GetInt32() : 0;
                return (true, newTotal, "");
            }
            catch { return (false, 0, "Greška pri oduzimanju poena."); }
        }

        // Sačuvaj recept u historiju
        public async Task<bool> SaveRecipeAsync(string recipeName, string recipeText)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PostAsJsonAsync("api/fridge/save-recipe",
                    new { recipeName, recipeText });
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        // Dohvati sačuvane recepte (zadnjih 7 dana)
        public async Task<List<SavedRecipeDto>> GetSavedRecipesAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/fridge/saved-recipes");
                if (!response.IsSuccessStatusCode) return new();
                var result = await response.Content.ReadFromJsonAsync<SavedRecipesResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return result?.Recipes ?? new();
            }
            catch { return new(); }
        }

        public async Task<CuisineAvailabilityResponse?> GetCuisineAvailabilityAsync(string? mealType = null, string? dietary = null)
        {
            try
            {
                await EnsureTokenAsync();
                var body = new { mealType, dietary };
                var response = await _http.PostAsJsonAsync("api/fridge/cuisine-availability", body);
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<CuisineAvailabilityResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task StreamRecipeAsync(
            string mealName, string? cuisine, string? dietary, UserHealthDto? health,
            Action<string> onChunk, CancellationToken ct = default)
        {
            await EnsureTokenAsync();
            var body = new
            {
                mealName, cuisine, dietary,
                health = health == null ? null : new
                {
                    health.HasDiabetes, health.IsVegetarian, health.IsVegan,
                    health.IsLactoseIntolerant, health.IsGlutenIntolerant, health.Allergies
                }
            };
            var request = new HttpRequestMessage(HttpMethod.Post, "api/fridge/recipe-stream");
            request.Content = System.Net.Http.Json.JsonContent.Create(body);

            // Task.Run je obavezan na Androidu — NetworkOnMainThreadException ako se čita stream na UI threadu
            await Task.Run(async () =>
            {
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode) return;

                using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var reader = new StreamReader(stream);

                while (!reader.EndOfStream && !ct.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(ct);
                    if (string.IsNullOrEmpty(line) || !line.StartsWith("data: ")) continue;
                    var data = line[6..];
                    if (data == "[DONE]") break;
                    // Dekoduj JSON string da bi vratio prave \n iz recepta
                    try
                    {
                        var decoded = System.Text.Json.JsonSerializer.Deserialize<string>(data) ?? data;
                        onChunk(decoded);
                    }
                    catch { onChunk(data); }
                }
            }, ct);
        }

        public async Task<RedeemChefResponse?> RedeemChefAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.PostAsync("api/user/redeem-chef", null);
                return await response.Content.ReadFromJsonAsync<RedeemChefResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<ReceiptDetailResponse?> GetReceiptItemsAsync(string iic)
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync($"api/user/receipts/{Uri.EscapeDataString(iic)}/items");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<ReceiptDetailResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<List<UserReceiptSummary>?> GetReceiptsAsync()
        {
            try
            {
                await EnsureTokenAsync();
                var response = await _http.GetAsync("api/user/receipts");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<List<UserReceiptSummary>>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<List<SellerItem>?> GetSellersAsync()
        {
            var response = await _http.GetAsync("api/shopping/sellers");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<List<SellerItem>>();
        }

        public async Task<OptimizeResponse?> OptimizeAsync(
            List<int> productIds,
            double? latitude = null,
            double? longitude = null,
            double? radiusKm = null,
            List<int>? sellerIds = null)
        {
            var response = await _http.PostAsJsonAsync("api/shopping/optimize", new
            {
                productIds,
                latitude,
                longitude,
                radiusKm,
                sellerIds
            });

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
            return await response.Content.ReadFromJsonAsync<OptimizeResponse>();
        }





        public async Task<List<SellerLocation>?> GetSellerLocationsAsync(
    int sellerId,
    double? lat = null,
    double? lon = null,
    double? radiusKm = null)
        {
            var url = $"api/shopping/locations/{sellerId}";
            var queryParams = new List<string>();
            if (lat.HasValue) queryParams.Add($"lat={lat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (lon.HasValue) queryParams.Add($"lon={lon.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (radiusKm.HasValue) queryParams.Add($"radiusKm={radiusKm.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (queryParams.Any()) url += "?" + string.Join("&", queryParams);

            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<List<SellerLocation>>();
        }







        public async Task<FamilyInfo?> GetMyFamilyAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/family/my");
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    // Redirect na login samo ako je korisnik bio ulogovan (token postojao)
                    var existingToken = await SecureStorage.GetAsync("jwt_token");
                    if (!string.IsNullOrEmpty(existingToken))
                        await HandleUnauthorized();
                    return null;
                }
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<FamilyInfo>(
                    new System.Text.Json.JsonSerializerOptions
                    { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<FamilyInfo?> CreateFamilyAsync(string name, string? nickname = null)
        {
            var response = await _http.PostAsJsonAsync("api/family/create",
                new { name, nickname });
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
            return await response.Content.ReadFromJsonAsync<FamilyInfo>(
                new System.Text.Json.JsonSerializerOptions
                { PropertyNameCaseInsensitive = true });
        }

        public async Task<FamilyInfo?> JoinFamilyAsync(string inviteCode, string? nickname = null)
        {
            var response = await _http.PostAsJsonAsync(
                $"api/family/join/{inviteCode.ToUpper().Trim()}",
                new { nickname });
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
            return await response.Content.ReadFromJsonAsync<FamilyInfo>(
                new System.Text.Json.JsonSerializerOptions
                { PropertyNameCaseInsensitive = true });
        }

        public async Task LeaveFamilyAsync()
        {
            var response = await _http.DeleteAsync("api/family/leave");
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
        }

        public async Task DisbandFamilyAsync()
        {
            var response = await _http.DeleteAsync("api/family/disband");
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
        }

        public async Task KickMemberAsync(string userId)
        {
            var response = await _http.DeleteAsync($"api/family/kick/{userId}");
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
        }

        public async Task<string?> RefreshInviteCodeAsync()
        {
            var response = await _http.PostAsync("api/family/refresh-code",
                new StringContent(""));
            if (!response.IsSuccessStatusCode) return null;
            var result = await response.Content
                .ReadFromJsonAsync<System.Text.Json.JsonElement>();
            return result.GetProperty("InviteCode").GetString();
        }

        public async Task SetNicknameAsync(string? nickname)
        {
            await _http.PatchAsJsonAsync("api/family/nickname", new { nickname });
        }

        public async Task<List<FamilyMemberVm>?> GetFamilyMembersAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/family/members");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<List<FamilyMemberVm>>(
                    new System.Text.Json.JsonSerializerOptions
                    { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        // ── Family: zajednička korpa ─────────────────────────────────────────

        public async Task<FamilyCartResponse?> GetFamilyCartAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/family/cart");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<FamilyCartResponse>(
                    new System.Text.Json.JsonSerializerOptions
                    { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<AddToCartResult?> AddToFamilyCartAsync(
            int productId, decimal quantity = 1, string? note = null)
        {
            var response = await _http.PostAsJsonAsync("api/family/cart/add",
                new { productId, quantity, note });
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<AddToCartResult>(
                new System.Text.Json.JsonSerializerOptions
                { PropertyNameCaseInsensitive = true });
        }

        public async Task RemoveFamilyCartItemAsync(int itemId)
        {
            var response = await _http.DeleteAsync($"api/family/cart/{itemId}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                await HandleUnauthorized();
        }

        public async Task UpdateFamilyCartQtyAsync(int itemId, decimal quantity)
        {
            await _http.PutAsJsonAsync($"api/family/cart/{itemId}/qty", new { quantity });
        }

        public async Task ClearMyFamilyCartItemsAsync()
        {
            await _http.DeleteAsync("api/family/cart/clear-mine");
        }

        public async Task<FamilyOptimizeResponse?> OptimizeFamilyCartAsync(
            double? latitude = null,
            double? longitude = null,
            double? radiusKm = null,
            List<int>? sellerIds = null,
            List<string>? memberIds = null)
        {
            var response = await _http.PostAsJsonAsync("api/family/cart/optimize", new
            {
                latitude,
                longitude,
                radiusKm,
                sellerIds,
                memberIds
            });

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }
            return await response.Content.ReadFromJsonAsync<FamilyOptimizeResponse>(
                new System.Text.Json.JsonSerializerOptions
                { PropertyNameCaseInsensitive = true });
        }







        // ── User cart sync ────────────────────────────────────────────────────

        public async Task<List<ServerCartItem>?> GetUserCartAsync()
        {
            try
            {
                var resp = await _http.GetAsync("api/usercart");
                if (!resp.IsSuccessStatusCode) return null;
                return await resp.Content.ReadFromJsonAsync<List<ServerCartItem>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task UpsertCartItemAsync(int productId, string productName, decimal quantity, bool naMjeru)
        {
            try { await _http.PutAsJsonAsync("api/usercart", new { productId, productName, quantity, naMjeru }); }
            catch { }
        }

        public async Task DeleteCartItemAsync(int productId)
        {
            try { await _http.DeleteAsync($"api/usercart/{productId}"); }
            catch { }
        }

        public async Task ClearUserCartAsync()
        {
            try { await _http.DeleteAsync("api/usercart"); }
            catch { }
        }

        // ---- Product detail ----
        public async Task<ProductDetail?> GetProductDetailAsync(int id)
        {
            try
            {
                return await _http.GetFromJsonAsync<ProductDetail>(
                    $"api/product/{id}",
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { return null; }
        }

        public async Task<List<SimilarProductItem>> GetSimilarProductsAsync(int id)
        {
            try
            {
                return await _http.GetFromJsonAsync<List<SimilarProductItem>>(
                    $"api/product/{id}/similar",
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
            }
            catch { return new(); }
        }

        // ---- Favorites ----
        public async Task<List<ProductItem>> GetFavoritesAsync()
        {
            try
            {
                var resp = await _http.GetAsync("api/favorite");
                if (!resp.IsSuccessStatusCode) return new();
                var json = await resp.Content.ReadAsStringAsync();
                return System.Text.Json.JsonSerializer.Deserialize<List<ProductItem>>(json,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
            }
            catch { return new(); }
        }

        public async Task<List<int>> GetFavoriteIdsAsync()
        {
            try
            {
                var resp = await _http.GetAsync("api/favorite/ids");
                if (!resp.IsSuccessStatusCode) return new();
                var json = await resp.Content.ReadAsStringAsync();
                return System.Text.Json.JsonSerializer.Deserialize<List<int>>(json,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
            }
            catch { return new(); }
        }

        public async Task<bool?> ToggleFavoriteAsync(int productId)
        {
            try
            {
                var resp = await _http.PostAsync($"api/favorite/{productId}", null);
                if (!resp.IsSuccessStatusCode) return null;
                var json = await resp.Content.ReadAsStringAsync();
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                return doc.RootElement.GetProperty("isFavorite").GetBoolean();
            }
            catch { return null; }
        }

    }

    public class ServerCartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal Quantity { get; set; }
        public bool NaMjeru { get; set; }
        public decimal? Price { get; set; }
    }

    public class EdibleCheckResponse
    {
        public List<EdibleCheckResult> Items { get; set; } = new();
    }

    public class EdibleCheckResult
    {
        public string Name { get; set; } = "";
        public bool IsEdible { get; set; }
    }

    public class AddToFridgeRequest
    {
        public string? ReceiptIic { get; set; }
        public List<FridgeItemInput> Items { get; set; } = new();
    }

    public class FridgeItemInput
    {
        public string? NazivStavke { get; set; }
        public decimal? Quantity { get; set; }
    }

    // Response modeli
    public class RegisterResponse
    {
        public bool RequiresConfirmation { get; set; }
        public string? Error { get; set; }
    }

    public class LoginResponse
    {
        public string Token { get; set; } = null!;
        public UserInfo User { get; set; } = null!;
    }

    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; } = null!;
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
    }

    public class ProductListResponse
    {
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public List<ProductItem> Data { get; set; } = new();
    }

    public class ProductItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Photo { get; set; }
        public decimal? Price { get; set; }
        public decimal? RegularPrice { get; set; }
        public decimal? Weight { get; set; }
        public string? WeightType { get; set; }
        public string? TypeOfPackaging { get; set; }
        public int? NumberInPackaging { get; set; }
        public string? Category { get; set; }
        public int? DiscountPercent { get; set; }
        public bool NaMjeru { get; set; }
        public bool IsAgeRestricted { get; set; }
        public List<SellerPrice> Prices { get; set; } = new();
    }

    public class SellerPrice
    {
        public int SellerId { get; set; }
        public decimal Price { get; set; }
        public decimal? RegularPrice { get; set; }
    }

    public class ProductDetail
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Category { get; set; }
        public int? CategoryId { get; set; }
        public bool NaMjeru { get; set; }
        public string? Manufacturer { get; set; }
        public decimal? Weight { get; set; }
        public string? WeightType { get; set; }
        public string? Description { get; set; }
        public List<ProductPhoto> Photos { get; set; } = new();
        public List<DetailSellerPrice> Prices { get; set; } = new();
    }

    public class ProductPhoto
    {
        public string? Name { get; set; }
        public bool Featured { get; set; }
    }

    public class DetailSellerPrice
    {
        public int SellerId { get; set; }
        public string? SellerName { get; set; }
        public decimal Price { get; set; }
        public decimal? RegularPrice { get; set; }
    }

    public class SimilarProductItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public decimal? Price { get; set; }
        public decimal? RegularPrice { get; set; }
        public decimal SimilarityScore { get; set; }
        public List<SellerPrice> Prices { get; set; } = new();
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public int? ParentId { get; set; }
        public List<Category> Children { get; set; } = new();
    }


    public class SellerItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class SellerLocation
    {
        public int SellerId { get; set; }
        public string? SellerName { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
    }

    public class FridgeItem
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string? NazivStavke { get; set; }
        public string? ProductName { get; set; }
        public string? Photo { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? Weight { get; set; }
        public string? WeightType { get; set; }
        public DateTime? AddedDate { get; set; }
        public string? AddedFromQr { get; set; }
        public bool IsMatched { get; set; }
    }


    // Fridge search model
    public class FridgeSearchItem
    {
        [System.Text.Json.Serialization.JsonPropertyName("id")]
        public int Id { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("weightType")]
        public string? WeightType { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("weight")]
        public decimal? Weight { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("numberInPackaging")]
        public int? NumberInPackaging { get; set; }

        public string UnitDisplay => (WeightType?.ToLower()) switch
        {
            "g"  => $"mjeri se u gramima",
            "kg" => $"mjeri se u kilogramima",
            "ml" => $"mjeri se u mililitrima",
            "l"  => $"mjeri se u litrima",
            _    => $"mjeri se u komadima"
        };
    }

    // Chef modeli
    public class RecipeStatusResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("pointsBalance")]
        public int PointsBalance { get; set; }
    }

    public class RecipeUsageInfo
    {
        public int UsedCount { get; set; }
        public int FreeLimit { get; set; }
        public int Remaining { get; set; }
    }

    public class RecipeViewModel
    {
        public string Name { get; set; } = "";
        public string PrepTime { get; set; } = "";
        public string CookTime { get; set; } = "";
        public string Difficulty { get; set; } = "";
        public string Calories { get; set; } = "";
        public List<string> Ingredients { get; set; } = new();
        public List<string> Steps { get; set; } = new();
        public List<string> MissingIngredients { get; set; } = new();
        public string Tip { get; set; } = "";
    }

    public class RecipeGenerationResponse
    {
        public bool IsPremiumRequired { get; set; }
        public List<RecipeViewModel>? Recipes { get; set; }
        public RecipeUsageInfo? UsageInfo { get; set; }
    }

    public class FamilyInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string InviteCode { get; set; } = "";
        public bool IsOwner { get; set; }
        public string MyRole { get; set; } = "member";
        public List<FamilyMemberVm> Members { get; set; } = new();
    }

    public class FamilyMemberVm
    {
        public string UserId { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Role { get; set; } = "member";
        public bool IsOwner => Role == "owner";
    }

    public class FamilyCartResponse
    {
        public int? GroupId { get; set; }
        public decimal Total { get; set; }
        public List<SharedCartItemVm> Items { get; set; } = new();
    }

    public class SharedCartItemVm
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string? Photo { get; set; }
        public decimal? Price { get; set; }
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
        public string AddedByUserId { get; set; } = "";
        public string AddedByName { get; set; } = "";
        public bool IsMyItem { get; set; }
        public bool NaMjeru { get; set; }
    }

    public class AddToCartResult
    {
        public int Id { get; set; }
        public decimal Quantity { get; set; }
        public bool Updated { get; set; }
    }

    public class FamilyOptimizeResponse
    {
        public List<FamilyStoreGroup> StoreGroups { get; set; } = new();
        public decimal OptimizedTotal { get; set; }
        public decimal SavingsVsSingleStore { get; set; }
        public string? CheapestSingleStore { get; set; }
        public string? SavingsBaselineName { get; set; }
        public List<int> MissingProducts { get; set; } = new();
        public bool NoStoresInRadius { get; set; }
    }

    public class FamilyStoreGroup
    {
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public List<FamilyStoreItem> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }
        public FamilyAssignedMember? AssignedMember { get; set; }
    }

    public class FamilyStoreItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal Price { get; set; }
        public decimal TotalQuantity { get; set; }
        public List<string> Contributors { get; set; } = new();
    }

    public class FamilyAssignedMember
    {
        public string UserId { get; set; } = "";
        public string DisplayName { get; set; } = "";
    }

    public class UserProfileDto
    {
        public string? FirstName   { get; set; }
        public string? LastName    { get; set; }
        public string? Email       { get; set; }
        public string? Phone       { get; set; }
        public string? Address     { get; set; }
        public string? City        { get; set; }
        public string? PostalCode  { get; set; }
        public string? DateOfBirth { get; set; }

        public bool IsAdult =>
            DateOnly.TryParse(DateOfBirth, out var dob) &&
            dob.AddYears(18) <= DateOnly.FromDateTime(DateTime.Today);
    }

    public class UserHealthDto
    {
        public bool    HasDiabetes         { get; set; }
        public bool    IsVegetarian        { get; set; }
        public bool    IsVegan             { get; set; }
        public bool    IsLactoseIntolerant { get; set; }
        public bool    IsGlutenIntolerant  { get; set; }
        public string? Allergies           { get; set; }
        public string? DietaryNotes        { get; set; }
    }

    public class UserPointsResponse
    {
        public int Total { get; set; }
        public List<PointHistoryItem> History { get; set; } = new();
    }

    public class PointHistoryItem
    {
        public int     Points      { get; set; }
        public string  Source      { get; set; } = "";
        public string? ReferenceId { get; set; }
        public DateTime CreatedAt  { get; set; }
    }

    public class MealSuggestionsResponse
    {
        public List<MealSuggestion> Suggestions { get; set; } = new();
    }

    public class MealSuggestion
    {
        public int           Id          { get; set; }
        public int           MealId      { get; set; }
        public string        Name        { get; set; } = "";
        public bool          Available   { get; set; }
        public List<string>  Missing     { get; set; } = new();
        public List<string>  Substitutes { get; set; } = new();
    }

    public class PantryResponse
    {
        public bool                IsFirstTime { get; set; }
        public List<PantryItemDto> Items       { get; set; } = new();
    }

    public class PantryItemDto
    {
        public string Key       { get; set; } = "";
        public string Label     { get; set; } = "";
        public bool   IsChecked { get; set; }
    }

    public class CuisineAvailabilityResponse
    {
        public List<CuisineAvailItem> Cuisines { get; set; } = new();
    }

    public class CuisineAvailItem
    {
        public string CuisineKey      { get; set; } = "";
        public int    Available        { get; set; }
        public int    AlmostAvailable  { get; set; }
        public int    Total            { get; set; }
    }

    public class MealDetailResponse
    {
        public int                   Id              { get; set; }
        public string                Name            { get; set; } = "";
        public string                MealType        { get; set; } = "";
        public bool                  IsFasting       { get; set; }
        public int                   PrepTimeMinutes { get; set; }
        public string?               Description     { get; set; }
        public string?               Instructions    { get; set; }  // JSON array string
        public string                CuisineName     { get; set; } = "";
        public List<MealIngredientDto> Ingredients   { get; set; } = new();
    }

    public class MealIngredientDto
    {
        public string  Name       { get; set; } = "";
        public decimal Amount     { get; set; }
        public string  Unit       { get; set; } = "";
        public bool    IsOptional { get; set; }
    }

    public class RedeemChefResponse
    {
        public bool    Success  { get; set; }
        public string? Message  { get; set; }
        public int     NewTotal { get; set; }
    }

    public class UserReceiptSummary
    {
        public int      Id          { get; set; }
        public string?  Iic         { get; set; }
        public string?  SellerName  { get; set; }
        public int      ItemCount   { get; set; }
        public decimal? TotalAmount { get; set; }
        public DateTime ScannedAt   { get; set; }
    }

    public class ReceiptDetailResponse
    {
        public string?  Iic         { get; set; }
        public string?  SellerName  { get; set; }
        public DateTime ScannedAt   { get; set; }
        public int      ItemCount   { get; set; }
        public decimal? TotalAmount { get; set; }
        public List<ReceiptLineItem> Items { get; set; } = new();
    }

    public class ReceiptLineItem
    {
        public string?  Naziv          { get; set; }
        public decimal  CijenaPoKomadu { get; set; }
        public decimal? CijenaUkupno   { get; set; }
        public decimal? Kolicina       { get; set; }
        public string?  JedinicaMjere  { get; set; }
        public bool     IsMatched      { get; set; }
    }

    public class SavedRecipesResponse
    {
        public List<SavedRecipeDto> Recipes { get; set; } = new();
    }

    public class SavedRecipeDto
    {
        public int      Id          { get; set; }
        public string   Filter      { get; set; } = "";  // naziv jela
        public string   RecipeJson  { get; set; } = "";  // tekst recepta
        public DateTime GeneratedAt { get; set; }
    }
}