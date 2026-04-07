using System.Collections.ObjectModel;
using System.ComponentModel;
using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class SharedCartPage : ContentPage
    {
        private readonly FamilyCartService _family;
        private readonly ApiService _api;
        private bool _isShowingImage = false;
        private ObservableCollection<SharedCartItemDisplayVm> _vms = new();
        private Dictionary<int, List<ApiService.AlternativeProduct>> _alternatives = new();

        public SharedCartPage(FamilyCartService family, ApiService api)
        {
            InitializeComponent();
            _family = family;
            _api = api;
            _family.CartChanged += OnCartChanged;
            CartCollection.ItemsSource = _vms;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _family.RefreshAsync();
            RefreshList();
            await LoadAlternatives();
        }

        private async Task LoadAlternatives()
        {
            var productIds = _family.Items.Select(i => i.ProductId).ToList();
            if (!productIds.Any()) return;

            var result = await _api.GetAlternativesAsync(productIds);
            _alternatives = result ?? new();

            foreach (var item in _family.Items)
            {
                if (!_alternatives.TryGetValue(item.ProductId, out var alts)) continue;
                var vm = _vms.FirstOrDefault(v => v.ProductId == item.ProductId);
                if (vm != null)
                    vm.HasCheaperAlternative = alts.Any();
            }
        }

        private async void OnSwapClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var productId = (int)btn.CommandParameter;

            if (!_alternatives.TryGetValue(productId, out var alts) || !alts.Any())
            {
                await DisplayAlert("Nema zamjene", "Nema alternativa za ovaj proizvod.", "OK");
                return;
            }

            var familyItem = _family.Items.FirstOrDefault(i => i.ProductId == productId);
            if (familyItem == null) return;

            var popup = new AlternativesPopupPage(familyItem.ProductName, familyItem.Price, null, alts);
            await Navigation.PushModalAsync(popup, false);
            var selected = await popup.Result;
            if (selected == null) return;

            await _family.RemoveAsync(familyItem.Id);
            await _family.AddAsync(selected.ProductId, selected.Name ?? "", selected.Price, selected.Photo, familyItem.Quantity);
            RefreshList();
            await LoadAlternatives();
        }

        private void OnCartChanged() =>
            MainThread.BeginInvokeOnMainThread(RefreshList);

        private void RefreshList()
        {
            var current = _family.Items.ToList();

            // Ukloni stavke koje više nisu u korpi
            for (int i = _vms.Count - 1; i >= 0; i--)
            {
                if (!current.Any(c => c.Id == _vms[i].Id))
                    _vms.RemoveAt(i);
            }

            // Ažuriraj postojeće i dodaj nove
            for (int i = 0; i < current.Count; i++)
            {
                var src = current[i];
                var existing = _vms.FirstOrDefault(v => v.Id == src.Id);
                if (existing != null)
                    existing.UpdateFrom(src);
                else
                    _vms.Insert(Math.Min(i, _vms.Count), new SharedCartItemDisplayVm(src));
            }

            UpdateTotal();
        }

        private void UpdateTotal()
        {
            var total = _family.Items.Sum(i => (i.Price ?? 0) * i.Quantity);
            TotalLabel.Text = $"{total:F2} €";
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            await _family.RefreshAsync();
            RefreshList();
            Refresher.IsRefreshing = false;
        }

        // ── Slika fullscreen ────────────────────────────────────────────────

        private async void OnProductImageTapped(object sender, TappedEventArgs e)
        {
            if (_isShowingImage) return;
            if (e.Parameter is not int productId) return;

            _isShowingImage = true;
            try
            {
                var page = new ContentPage { BackgroundColor = Colors.Black };
                var imgGrid = new Grid { BackgroundColor = Colors.Black };
                imgGrid.Children.Add(new Image
                {
                    Source = new UriImageSource
                    {
                        Uri = new Uri($"https://api.napopustu.me/api/product/{productId}/photo"),
                        CacheValidity = TimeSpan.FromDays(7)
                    },
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                });
                var closeBtn = new Button
                {
                    Text = "✕", FontSize = 18,
                    BackgroundColor = Color.FromArgb("#99000000"),
                    TextColor = Colors.White,
                    CornerRadius = 20, WidthRequest = 40, HeightRequest = 40,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Start,
                    Margin = new Thickness(0, 44, 16, 0)
                };

                bool dismissed = false;
                async Task DismissAsync()
                {
                    if (dismissed) return;
                    dismissed = true;
                    _isShowingImage = false;
                    await Navigation.PopModalAsync(false);
                }

                closeBtn.Clicked += async (s, ev) => await DismissAsync();
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (s, ev) => await DismissAsync();
                imgGrid.GestureRecognizers.Add(tap);
                imgGrid.Children.Add(closeBtn);
                page.Content = imgGrid;
                await Navigation.PushModalAsync(page, false);
            }
            catch
            {
                _isShowingImage = false;
            }
        }

        // ── Expand / collapse fine buttons ──────────────────────────────────

        private void OnItemTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not SharedCartItemDisplayVm vm) return;

            var expand = !vm.IsExpanded;
            foreach (var v in _vms)
                v.IsExpanded = false;
            vm.IsExpanded = expand;
        }

        // ── Fina dugmad (+100g, -500g, +1, -5...) ───────────────────────────

        private async void OnQuickQty(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var vm = btn.BindingContext as SharedCartItemDisplayVm;
            if (vm == null) return;
            if (!decimal.TryParse(btn.CommandParameter?.ToString(),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var delta)) return;

            var item = _family.Items.FirstOrDefault(i => i.Id == vm.Id);
            if (item == null) return;

            var newQty = Math.Round(item.Quantity + delta, 3);

            if (newQty <= 0)
            {
                bool confirm = await DisplayAlert("Obriši stavku",
                    $"Ukloni {item.ProductName} iz korpe?", "Da", "Odustani");
                if (!confirm) return;
                _vms.Remove(vm);
                await _family.RemoveAsync(vm.Id);
            }
            else
            {
                // Direktan VM update — bez CartChanged, nema scroll na vrh
                item.Quantity = newQty;
                vm.UpdateFrom(item);
                UpdateTotal();
                await _family.UpdateQtyAsync(vm.Id, newQty, silent: true);
            }
        }

        // ── +/- dugmad ───────────────────────────────────────────────────────

        private async void OnIncreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int itemId) return;
            var item = _family.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return;

            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity + step, 3);

            // Direktan VM update — bez CartChanged, nema scroll na vrh
            item.Quantity = newQty;
            var vm = _vms.FirstOrDefault(v => v.Id == itemId);
            vm?.UpdateFrom(item);
            UpdateTotal();

            await _family.UpdateQtyAsync(itemId, newQty, silent: true);
        }

        private async void OnDecreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int itemId) return;
            var item = _family.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return;

            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity - step, 3);

            if (newQty <= 0)
            {
                bool confirm = await DisplayAlert("Obriši stavku",
                    $"Ukloni {item.ProductName} iz korpe?", "Da", "Odustani");
                if (!confirm) return;
                var vm = _vms.FirstOrDefault(v => v.Id == itemId);
                if (vm != null) _vms.Remove(vm);
                await _family.RemoveAsync(itemId);
            }
            else
            {
                // Direktan VM update — bez CartChanged, nema scroll na vrh
                item.Quantity = newQty;
                var vm = _vms.FirstOrDefault(v => v.Id == itemId);
                vm?.UpdateFrom(item);
                UpdateTotal();
                await _family.UpdateQtyAsync(itemId, newQty, silent: true);
            }
        }

        private async void OnClearMineClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Obriši moje stavke",
                "Ukloniti sve tvoje stavke iz zajedničke korpe?", "Da", "Odustani");
            if (!ok) return;

            try
            {
                await _api.ClearMyFamilyCartItemsAsync();
                await _family.RefreshAsync();
                RefreshList();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        private async void OnOptimizeClicked(object sender, EventArgs e)
        {
            if (!_family.Items.Any())
            {
                await DisplayAlert("Prazna korpa",
                    "Dodaj proizvode u zajedničku korpu prvo.", "OK");
                return;
            }
            await Shell.Current.GoToAsync("//familyoptimize");
        }
    }

    public class SharedCartItemDisplayVm : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private SharedCartItemVm _src;

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value) return;
                _isExpanded = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
            }
        }

        private bool _hasCheaperAlternative;
        public bool HasCheaperAlternative
        {
            get => _hasCheaperAlternative;
            set
            {
                if (_hasCheaperAlternative == value) return;
                _hasCheaperAlternative = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasCheaperAlternative)));
            }
        }

        public SharedCartItemDisplayVm(SharedCartItemVm src) => _src = src;

        public void UpdateFrom(SharedCartItemVm src)
        {
            _src = src;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QuantityDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Price)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PriceDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalDisplay)));
        }

        public int Id => _src.Id;
        public int ProductId => _src.ProductId;
        public string ProductName => _src.ProductName;
        public string? Photo => _src.Photo;
        public decimal? Price => _src.Price;
        public decimal Quantity => _src.Quantity;
        public string? Note => _src.Note;
        public bool IsMyItem => true; // svi članovi mogu editovati bilo čiju stavku
        public bool IsOwnItem => _src.IsMyItem; // koristi se samo za boju labele
        public bool IsStepperVisible => true;
        public bool NaMjeru => _src.NaMjeru;
        public bool IsNotNaMjeru => !_src.NaMjeru;
        public string AddedByLabel => _src.AddedByName;
        public string AddedByColor => _src.IsMyItem ? "#E63946" : "#888888"; // IsOwnItem

        public string PriceDisplay => _src.Price.HasValue
            ? $"{_src.Price.Value:F2} €" + (_src.NaMjeru ? "/kg" : "/kom")
            : "";

        public string TotalDisplay => _src.Price.HasValue && _src.Price.Value > 0
            ? $"{_src.Price.Value * _src.Quantity:F2} €"
            : "";

        public string QuantityDisplay
        {
            get
            {
                if (_src.NaMjeru)
                    return $"{_src.Quantity:0.0} kg";
                var qty = _src.Quantity;
                return qty % 1 == 0 ? ((int)qty).ToString() : $"{qty:0.#}";
            }
        }
    }
}
