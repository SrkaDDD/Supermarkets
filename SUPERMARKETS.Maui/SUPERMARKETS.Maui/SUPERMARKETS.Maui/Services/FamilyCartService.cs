using System.ComponentModel;

namespace SUPERMARKETS.Maui.Services
{
    // ── FamilyCartService ────────────────────────────────────────────────────
    // Singleton koji drži stanje familijske grupe i zajedničke korpe u memoriji.
    // Sinkronizuje se sa serverom pri svakom OnAppearing relevantnih stranica.
    public class FamilyCartService
    {
        private readonly ApiService _api;

        public FamilyInfo? CurrentGroup { get; private set; }
        public List<SharedCartItemVm> Items { get; private set; } = new();
        public bool IsInFamily => CurrentGroup != null;
        public int Count => Items.Count;

        public event Action? FamilyChanged;
        public event Action? CartChanged;

        public FamilyCartService(ApiService api)
        {
            _api = api;
        }

        // Učitaj grupu i korpu sa servera — poziva se pri pokretanju i OnAppearing
        public async Task RefreshAsync()
        {
            try
            {
                var group = await _api.GetMyFamilyAsync();
                CurrentGroup = group;

                if (group != null)
                {
                    var cart = await _api.GetFamilyCartAsync();
                    Items = cart?.Items ?? new();
                    CartChanged?.Invoke();
                }
                else
                {
                    Items = new();
                    CartChanged?.Invoke();
                }

                FamilyChanged?.Invoke();
            }
            catch
            {
                // Tiho — ne rušimo UI ako server nije dostupan
            }
        }

        // Dodaj proizvod u zajedničku korpu (optimistički update + API)
        public async Task<bool> AddAsync(int productId, string productName,
            decimal? price, string? photo, decimal quantity = 1, string? note = null)
        {
            try
            {
                var result = await _api.AddToFamilyCartAsync(productId, quantity, note);
                if (result == null) return false;

                // Optimistički update lokalne liste
                var existing = Items.FirstOrDefault(i => i.ProductId == productId
                    && i.IsMyItem);
                if (existing != null)
                {
                    existing.Quantity += quantity;
                }
                else
                {
                    Items.Add(new SharedCartItemVm
                    {
                        Id = result.Id,
                        ProductId = productId,
                        ProductName = productName,
                        Price = price,
                        Photo = photo,
                        Quantity = quantity,
                        Note = note,
                        IsMyItem = true,
                        AddedByName = "Ti"
                    });
                }
                CartChanged?.Invoke();
                return true;
            }
            catch { return false; }
        }

        public async Task<bool> RemoveAsync(int itemId)
        {
            try
            {
                await _api.RemoveFamilyCartItemAsync(itemId);
                Items.RemoveAll(i => i.Id == itemId);
                CartChanged?.Invoke();
                return true;
            }
            catch { return false; }
        }

        public async Task<bool> UpdateQtyAsync(int itemId, decimal newQty, bool silent = false)
        {
            try
            {
                await _api.UpdateFamilyCartQtyAsync(itemId, newQty);
                var item = Items.FirstOrDefault(i => i.Id == itemId);
                if (item != null)
                {
                    if (newQty <= 0) Items.Remove(item);
                    else item.Quantity = newQty;
                }
                if (!silent) CartChanged?.Invoke();
                return true;
            }
            catch { return false; }
        }

        public void Clear()
        {
            Items.Clear();
            CartChanged?.Invoke();
        }

        public List<int> GetProductIds() => Items.Select(i => i.ProductId).Distinct().ToList();
    }

 
}
