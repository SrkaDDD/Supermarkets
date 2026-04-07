using SUPERMARKETS.Maui.Pages;
using System.ComponentModel;

namespace SUPERMARKETS.Maui.Services
{
    public class ShoppingCartService
    {
        private readonly List<CartItem> _items = new();
        private readonly ApiService _api;
        public IReadOnlyList<CartItem> Items => _items.AsReadOnly();
        public int Count => _items.Count;
        public event Action? CartChanged;

        public ShoppingCartService(ApiService api)
        {
            _api = api;
            Task.Run(async () => await LoadAndMergeAsync());
        }

        public void Add(ProductItemViewModel product)
        {
            var existing = _items.FirstOrDefault(i => i.ProductId == product.Id);
            if (existing != null)
            {
                existing.NaMjeru = product.NaMjeru;
                var step = product.NaMjeru ? 0.1m : 1m;
                existing.Quantity = Math.Round(existing.Quantity + step, 3);
            }
            else
                _items.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name ?? "",
                    Photo = product.Photo,
                    NaMjeru = product.NaMjeru,
                    Price = product.Price,
                    Quantity = product.NaMjeru ? 0.1m : 1m
                });
            CartChanged?.Invoke();
            _ = SaveToStorage();
            var item = _items.First(i => i.ProductId == product.Id);
            _ = SyncItemAsync(item);
        }

        public void Remove(int productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                _items.Remove(item);
                CartChanged?.Invoke();
                _ = SaveToStorage();
                _ = DeleteFromServerAsync(productId);
            }
        }

        public void Clear()
        {
            _items.Clear();
            CartChanged?.Invoke();
            _ = SaveToStorage();
            _ = ClearServerAsync();
        }

        private async Task DeleteFromServerAsync(int productId)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token)) return;
            _api.SetToken(token);
            await _api.DeleteCartItemAsync(productId);
        }

        private async Task ClearServerAsync()
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token)) return;
            _api.SetToken(token);
            await _api.ClearUserCartAsync();
        }

        public List<int> GetProductIds() => _items.Select(i => i.ProductId).ToList();

        public void IncreaseQuantity(int productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                var step = item.NaMjeru ? 0.1m : 1m;
                item.Quantity = Math.Round(item.Quantity + step, 3);
                CartChanged?.Invoke();
                _ = SaveToStorage();
                _ = SyncItemAsync(item);
            }
        }

        public void DecreaseQuantity(int productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                var step = item.NaMjeru ? 0.1m : 1m;
                var newQty = Math.Round(item.Quantity - step, 3);
                if (newQty <= 0)
                {
                    _items.Remove(item);
                    _ = DeleteFromServerAsync(productId);
                }
                else
                {
                    item.Quantity = newQty;
                    _ = SyncItemAsync(item);
                }
                CartChanged?.Invoke();
                _ = SaveToStorage();
            }
        }

        public void SetQuantitySilent(int productId, decimal qty)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                item.Quantity = qty;
                _ = SaveToStorage();
                _ = SyncItemAsync(item);
            }
        }

        private async Task SyncItemAsync(CartItem item)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token)) return;
            _api.SetToken(token);
            await _api.UpsertCartItemAsync(item.ProductId, item.ProductName, item.Quantity, item.NaMjeru);
        }

        private async Task SaveToStorage()
        {
            try
            {
                var json = System.Text.Json.JsonSerializer.Serialize(_items);
                await SecureStorage.SetAsync("cart_items", json);
            }
            catch { }
        }

        private async Task LoadAndMergeAsync()
        {
            // Učitaj lokalne stavke
            await LoadFromStorage();

            // Provjeri da li je korisnik prijavljen
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token)) return;
            _api.SetToken(token);  // race condition fix — postavi token eksplicitno

            // Uzmi serversku korpu — server je istina
            var serverItems = await _api.GetUserCartAsync();

            if (serverItems != null && serverItems.Count > 0)
            {
                // Server ima stavke — server je istina, zamijeni lokalno
                _items.Clear();
                foreach (var si in serverItems)
                {
                    _items.Add(new CartItem
                    {
                        ProductId = si.ProductId,
                        ProductName = si.ProductName,
                        Quantity = si.Quantity,
                        NaMjeru = si.NaMjeru,
                        Price = si.Price
                    });
                }
                CartChanged?.Invoke();
                await SaveToStorage();
            }
            else if (serverItems != null && serverItems.Count == 0)
            {
                // Server prazan — gurni lokalne stavke na server (prva sinhronizacija)
                var localItems = _items.ToList();
                foreach (var item in localItems.Where(x => x.ProductId > 0))
                {
                    await SyncItemAsync(item);
                }
            }
        }

        private async Task LoadFromStorage()
        {
            try
            {
                var json = await SecureStorage.GetAsync("cart_items");
                if (!string.IsNullOrEmpty(json))
                {
                    var items = System.Text.Json.JsonSerializer
                        .Deserialize<List<CartItem>>(json);
                    if (items != null)
                    {
                        _items.Clear();
                        _items.AddRange(items);
                        CartChanged?.Invoke();
                    }
                }
            }
            catch { }
        }
    }

    public class CartItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public string? Photo { get; set; }
        public bool NaMjeru { get; set; }
        public decimal? Price { get; set; }
        public decimal Quantity { get; set; }

        private bool _isPurchased = false;
        public bool IsPurchased
        {
            get => _isPurchased;
            set
            {
                _isPurchased = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPurchased)));
            }
        }

        private bool _hasCheaperAlternative = false;
        public bool HasCheaperAlternative
        {
            get => _hasCheaperAlternative;
            set
            {
                _hasCheaperAlternative = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(HasCheaperAlternative)));
            }
        }
    }
}
