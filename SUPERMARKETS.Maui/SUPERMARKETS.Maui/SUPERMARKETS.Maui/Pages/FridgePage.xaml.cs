using System.Collections.ObjectModel;
using System.ComponentModel;
using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public class FridgeDateGroup : ObservableCollection<FridgeItemViewModel>
    {
        public string DateLabel { get; set; } = "";
        public DateTime Date { get; set; }

        public FridgeDateGroup(DateTime date, IEnumerable<FridgeItemViewModel> items)
            : base(items)
        {
            Date = date;
            var today = DateTime.Today;
            var diff = (today - date.Date).Days;
            DateLabel = diff == 0 ? "Danas"
                      : diff == 1 ? "Juče"
                      : diff < 7  ? $"Prije {diff} dana"
                      : date.ToString("dd.MM.yyyy");
        }
    }

    public partial class FridgePage : ContentPage
    {
        private readonly ApiService _api;
        private List<FridgeItemViewModel> _items = new();

        public FridgePage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await Shell.Current.GoToAsync("//login");
                return;
            }

            _api.SetToken(token);
            await LoadFridge();
        }

        private async Task LoadFridge()
        {
            LoadingView.IsVisible = true;
            EmptyView.IsVisible = false;
            ContentView.IsVisible = false;

            try
            {
                var items = await _api.GetFridgeAsync();

                var grouped = items?
                    .GroupBy(i => i.ProductId.HasValue && i.ProductId > 0
                        ? $"id_{i.ProductId}"
                        : (i.ProductName ?? i.NazivStavke ?? "").ToLower().Trim())
                    .Select(g =>
                    {
                        var first = g.First();
                        return new FridgeItemViewModel
                        {
                            Id = first.Id,
                            AllIds = g.Select(x => x.Id).ToList(),
                            ProductId = first.ProductId,
                            ProductName = first.ProductName ?? first.NazivStavke ?? "Nepoznat proizvod",
                            PhotoUrl = first.ProductId.HasValue && first.ProductId > 0
                                ? $"https://api.napopustu.me/api/product/{first.ProductId}/photo"
                                : null,
                            Quantity = g.Sum(x => x.Quantity ?? 1),
                            WeightType = first.WeightType,
                            AddedDate = g.Max(x => x.AddedDate ?? DateTime.Now),
                            IsMatched = first.IsMatched
                        };
                    })
                    .OrderBy(i => i.ProductName)
                    .ToList();

                _items = grouped ?? new();

                LoadingView.IsVisible = false;

                if (!_items.Any())
                {
                    EmptyView.IsVisible = true;
                    return;
                }

                RebuildList();

                FridgeStatsLabel.Text = $"{_items.Count} stavki u frižideru";
                FridgeDateLabel.Text = $"Zadnje dodano: {_items.OrderByDescending(i => i.AddedDate).First().AddedDate:dd.MM.yyyy}";
                SubtitleLabel.Text = $"{_items.Count} proizvoda";
                ClearAllButton.IsVisible = true;
                ContentView.IsVisible = true;
            }
            catch (Exception ex)
            {
                LoadingView.IsVisible = false;
                await DisplayAlert("Greška", $"Nije moguće učitati frižider: {ex.Message}", "OK");
            }
        }

        private void RebuildList()
        {
            FridgeCollection.ItemsSource = null;
            FridgeCollection.ItemsSource = _items.OrderBy(i => i.ProductName).ToList();
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            await LoadFridge();
            RefreshView.IsRefreshing = false;
        }

        // Tap na naziv → toggle expand (samo za weight/volume)
        private void OnItemTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is FridgeItemViewModel item && item.IsExpandable)
                item.IsExpanded = !item.IsExpanded;
        }

        // Tap na foto → full screen
        private void OnPhotoTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is FridgeItemViewModel item && item.HasPhoto)
            {
                FullscreenImage.Source = item.PhotoUrl;
                FullscreenOverlay.IsVisible = true;
            }
        }

        private void OnFullscreenDismiss(object sender, EventArgs e)
        {
            FullscreenOverlay.IsVisible = false;
            FullscreenImage.Source = null;
        }

        private async void OnIncreaseQuantity(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeItemViewModel item)
            {
                item.Quantity += item.Step;
                await SaveQuantity(item);
            }
        }

        private async void OnDecreaseQuantity(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeItemViewModel item)
            {
                var newQty = item.Quantity - item.Step;
                if (newQty <= 0)
                {
                    bool confirm = await DisplayAlert("Ukloni?",
                        $"Ukloniti '{item.ProductName}' iz frižidera?", "Da", "Ne");
                    if (!confirm) return;
                    await DeleteItem(item);
                    return;
                }
                item.Quantity = newQty;
                await SaveQuantity(item);
            }
        }

        // Fine-grained: + dugmad
        private async void OnFineAdd(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeItemViewModel item
                && int.TryParse(btn.AutomationId, out var idx))
            {
                item.Quantity += item.GetIncrement(idx - 1);
                await SaveQuantity(item);
            }
        }

        // Fine-grained: - dugmad
        private async void OnFineSubtract(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeItemViewModel item
                && int.TryParse(btn.AutomationId, out var idx))
            {
                var newQty = item.Quantity - item.GetIncrement(idx - 1);
                if (newQty <= 0)
                {
                    bool confirm = await DisplayAlert("Ukloni?",
                        $"Ukloniti '{item.ProductName}' iz frižidera?", "Da", "Ne");
                    if (!confirm) return;
                    await DeleteItem(item);
                    return;
                }
                item.Quantity = newQty;
                await SaveQuantity(item);
            }
        }

        private async void OnQuantityTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not FridgeItemViewModel item) return;

            var hint = item.IsWeightBased
                ? $"Unesi količinu u {item.Unit} (npr. 250)"
                : "Unesi broj komada";

            var input = await DisplayPromptAsync(
                "Promijeni količinu",
                hint,
                initialValue: item.Quantity.ToString("G"),
                keyboard: Keyboard.Numeric);

            if (string.IsNullOrWhiteSpace(input)) return;

            if (decimal.TryParse(input.Replace(',', '.'),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out var newQty) && newQty > 0)
            {
                item.Quantity = newQty;
                await SaveQuantity(item);
            }
        }

        private async Task SaveQuantity(FridgeItemViewModel item)
        {
            try
            {
                await _api.UpdateFridgeQuantityAsync(item.Id, item.Quantity);
                FridgeStatsLabel.Text = $"{_items.Count} stavki u frižideru";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", $"ID:{item.Id} Q:{item.Quantity} Err:{ex.Message}", "OK");
            }
        }

        private async Task DeleteItem(FridgeItemViewModel item)
        {
            try
            {
                foreach (var id in item.AllIds.Any() ? item.AllIds : new List<int> { item.Id })
                    await _api.RemoveFromFridgeAsync(id);
                _items.Remove(item);

                if (!_items.Any())
                {
                    ContentView.IsVisible = false;
                    ClearAllButton.IsVisible = false;
                    EmptyView.IsVisible = true;
                    SubtitleLabel.Text = "Frižider je prazan";
                    return;
                }

                RebuildList();
                SubtitleLabel.Text = $"{_items.Count} proizvoda";
                FridgeStatsLabel.Text = $"{_items.Count} stavki u frižideru";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        private async void OnClearAllClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Isprazni frižider?",
                "Ovo će ukloniti sve stavke. Jesi li siguran?", "Da, isprazni", "Odustani");
            if (!confirm) return;

            try
            {
                await _api.ClearFridgeAsync();
                _items.Clear();
                FridgeCollection.ItemsSource = null;
                ContentView.IsVisible = false;
                ClearAllButton.IsVisible = false;
                EmptyView.IsVisible = true;
                SubtitleLabel.Text = "Frižider je prazan";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        private async void OnScanReceiptClicked(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//scan");

        private async void OnAddCustomClicked(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("addcustomfridge");
    }

    public class FridgeItemViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; set; }
        public List<int> AllIds { get; set; } = new();
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string? PhotoUrl { get; set; }
        public DateTime AddedDate { get; set; }
        public bool IsMatched { get; set; }
        public string? WeightType { get; set; }

        public bool HasPhoto => !string.IsNullOrEmpty(PhotoUrl);
        public bool HasNoPhoto => string.IsNullOrEmpty(PhotoUrl);

        public bool IsWeightBased =>
            WeightType != null &&
            new[] { "g", "ml", "kg", "l" }.Contains(WeightType.ToLower());

        // Samo weight/volume proizvodi imaju fine-grained dugmad
        public bool IsExpandable => IsWeightBased;

        public string Unit => WeightType?.ToLower() switch
        {
            "g"  => "g",
            "kg" => "kg",
            "ml" => "ml",
            "l"  => "l",
            _    => "kom"
        };

        // Korak za +/- dugmad
        public decimal Step => WeightType?.ToLower() switch
        {
            "g"  => 50m,
            "kg" => 0.5m,
            "ml" => 100m,
            "l"  => 0.1m,
            _    => 1m
        };

        // Fine-grained koraci (index 0-3, mali → veliki)
        private decimal[] GetIncrements() => Unit switch
        {
            "g"  => new[] { 5m,    10m,   50m,  100m },
            "kg" => new[] { 0.1m,  0.25m, 0.5m, 1m   },
            "ml" => new[] { 25m,   50m,   100m, 250m  },
            "l"  => new[] { 0.05m, 0.1m,  0.25m, 0.5m },
            _    => new[] { 1m,    2m,    5m,   10m   }
        };

        public decimal GetIncrement(int index) => GetIncrements()[index];

        private string FormatInc(decimal v)
        {
            var s = v == Math.Floor(v) ? $"{(int)v}" : $"{v}";
            return $"{s}{Unit}";
        }

        public string PlusInc1Label  => $"+{FormatInc(GetIncrements()[0])}";
        public string PlusInc2Label  => $"+{FormatInc(GetIncrements()[1])}";
        public string PlusInc3Label  => $"+{FormatInc(GetIncrements()[2])}";
        public string PlusInc4Label  => $"+{FormatInc(GetIncrements()[3])}";
        public string MinusInc1Label => $"-{FormatInc(GetIncrements()[0])}";
        public string MinusInc2Label => $"-{FormatInc(GetIncrements()[1])}";
        public string MinusInc3Label => $"-{FormatInc(GetIncrements()[2])}";
        public string MinusInc4Label => $"-{FormatInc(GetIncrements()[3])}";

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; Notify(); }
        }

        private decimal _quantity = 1;
        public decimal Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value;
                Notify();
                Notify(nameof(QuantityDisplay));
            }
        }

        public string QuantityDisplay => WeightType?.ToLower() switch
        {
            "ml" when _quantity >= 1000 => $"{_quantity / 1000:0.##} l",
            "g"  when _quantity >= 1000 => $"{_quantity / 1000:0.##} kg",
            "ml" => $"{_quantity:0} ml",
            "g"  => $"{_quantity:0} g",
            "kg" => $"{_quantity:0.###} kg",
            "l"  => $"{_quantity:0.##} l",
            _    => $"{(int)_quantity} kom"
        };

        private void Notify([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
