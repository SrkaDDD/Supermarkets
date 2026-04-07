using System.Collections.ObjectModel;
using System.ComponentModel;
using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ShoppingListPage : ContentPage
    {
        public static bool OpenFamilyTabOnNext { get; set; } = false;

        private readonly ShoppingCartService _cart;
        private readonly ApiService _api;
        private readonly FamilyCartService _family;
        private Dictionary<int, List<ApiService.AlternativeProduct>> _alternatives = new();
        private Dictionary<int, List<ApiService.AlternativeProduct>> _familyAlternatives = new();
        private bool _isFamilyTab = false;
        private bool _isShowingImage = false;

        private readonly ObservableCollection<MyCartItemDisplayVm> _myVms = new();
        private readonly ObservableCollection<SharedCartItemDisplayVm> _familyVms = new();

        public ShoppingListPage(ShoppingCartService cart, ApiService api, FamilyCartService family)
        {
            InitializeComponent();
            _cart = cart;
            _api = api;
            _family = family;
            _cart.CartChanged += OnCartChanged;
            _family.CartChanged += OnFamilyCartChanged;
            CartCollection.ItemsSource = _myVms;
            FamilyCartCollection.ItemsSource = _familyVms;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (OpenFamilyTabOnNext)
            {
                _isFamilyTab = true;
                OpenFamilyTabOnNext = false;
            }
            SwitchTab(_isFamilyTab);
            await _family.RefreshAsync();
            UpdateFamilyTabBadge();
            if (_isFamilyTab)
                RefreshFamilyList();
            else
                await LoadAlternatives();
        }

        // ── Tab switching ────────────────────────────────────────────────────

        private void OnMyTabTapped(object sender, TappedEventArgs e) => SwitchTab(false);
        private void OnFamilyTabTapped(object sender, TappedEventArgs e) => SwitchTab(true);

        private void SwitchTab(bool toFamily)
        {
            _isFamilyTab = toFamily;

            TabMyBorder.BackgroundColor = toFamily ? GetAppColor("AppBorder") : Color.FromArgb("#E63946");
            TabFamilyBorder.BackgroundColor = toFamily ? Color.FromArgb("#E63946") : GetAppColor("AppBorder");

            var myLabelColor = toFamily ? GetAppColor("AppTextSecondary") : Colors.White;
            var familyLabelColor = toFamily ? Colors.White : GetAppColor("AppTextSecondary");

            if (TabMyBorder.Content is Label myLbl) myLbl.TextColor = myLabelColor;
            if (TabFamilyBorder.Content is Grid g && g.Children[0] is Label fLbl)
                fLbl.TextColor = familyLabelColor;
            TabFamilyLabel.TextColor = familyLabelColor;

            MyListPanel.IsVisible = !toFamily;
            FamilyPanel.IsVisible = toFamily;

            BtnClear.IsVisible = !toFamily;
            BtnOptimize.IsVisible = !toFamily;
            BtnFamilyClear.IsVisible = toFamily;
            BtnFamilyOptimize.IsVisible = toFamily;

            if (toFamily)
            {
                UpdateFamilyPanelState();
                RefreshFamilyList();
                _ = LoadFamilyAlternatives();
            }
            else
            {
                _ = LoadAlternatives();
            }
        }

        private void UpdateFamilyPanelState()
        {
            var inFamily = _family.IsInFamily;
            NoFamilyView.IsVisible = !inFamily;
            FamilyCartView.IsVisible = inFamily;
        }

        private void UpdateFamilyTabBadge()
        {
            var count = _family.Items.Count;
            FamilyBadge.IsVisible = count > 0;
            FamilyBadgeLabel.Text = count.ToString();
        }

        // ── Moja lista ───────────────────────────────────────────────────────

        private async Task LoadAlternatives()
        {
            var productIds = _cart.Items.Select(i => i.ProductId).ToList();

            // Prikaži stavke odmah iz lokalnog cache-a — bez čekanja na API
            RefreshMyList();

            if (!productIds.Any()) return;

            var result = await _api.GetAlternativesAsync(productIds);
            _alternatives = result ?? new();

            foreach (var item in _cart.Items)
            {
                // Server already filters by price-per-unit — any returned alternative is cheaper
                item.HasCheaperAlternative = _alternatives.TryGetValue(item.ProductId, out var alts) && alts.Any();
            }

            RefreshMyList();
        }

        private void OnCartChanged() =>
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (!_isFamilyTab) await LoadAlternatives();
            });

        private void RefreshMyList()
        {
            var current = _cart.Items.ToList();

            for (int i = _myVms.Count - 1; i >= 0; i--)
            {
                if (!current.Any(c => c.ProductId == _myVms[i].ProductId))
                    _myVms.RemoveAt(i);
            }

            for (int i = 0; i < current.Count; i++)
            {
                var src = current[i];
                var existing = _myVms.FirstOrDefault(v => v.ProductId == src.ProductId);
                if (existing != null)
                    existing.UpdateFrom(src);
                else
                    _myVms.Insert(Math.Min(i, _myVms.Count), new MyCartItemDisplayVm(src));
            }

            UpdateMyTotal();
        }

        private void UpdateMyTotal()
        {
            var total = _cart.Items.Sum(i => (i.Price ?? 0) * i.Quantity);
            if (!_isFamilyTab) TotalLabel.Text = $"{total:F2} €";
        }

        private void OnMyItemTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not MyCartItemDisplayVm vm) return;
            var expand = !vm.IsExpanded;
            foreach (var v in _myVms) v.IsExpanded = false;
            vm.IsExpanded = expand;
        }

        private async void OnMyListDecreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int productId) return;
            var item = _cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item == null) return;
            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity - step, 3);
            if (newQty <= 0)
            {
                bool confirm = await DisplayAlert("Obriši stavku", $"Ukloni {item.ProductName} iz liste?", "Da", "Odustani");
                if (!confirm) return;
                _cart.Remove(productId);
            }
            else
            {
                _cart.SetQuantitySilent(productId, newQty);
                var vm = _myVms.FirstOrDefault(v => v.ProductId == productId);
                vm?.UpdateFrom(item);
                UpdateMyTotal();
            }
        }

        private void OnMyListIncreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int productId) return;
            var item = _cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item == null) return;
            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity + step, 3);
            _cart.SetQuantitySilent(productId, newQty);
            var vm = _myVms.FirstOrDefault(v => v.ProductId == productId);
            vm?.UpdateFrom(item);
            UpdateMyTotal();
        }

        private async void OnMyListQuickQty(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var vm = btn.BindingContext as MyCartItemDisplayVm;
            if (vm == null) return;
            if (!decimal.TryParse(btn.CommandParameter?.ToString(),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var delta)) return;

            var item = _cart.Items.FirstOrDefault(i => i.ProductId == vm.ProductId);
            if (item == null) return;
            var newQty = Math.Round(item.Quantity + delta, 3);

            if (newQty <= 0)
            {
                bool confirm = await DisplayAlert("Obriši stavku", $"Ukloni {item.ProductName} iz liste?", "Da", "Odustani");
                if (!confirm) return;
                _cart.Remove(vm.ProductId);
            }
            else
            {
                _cart.SetQuantitySilent(vm.ProductId, newQty);
                vm.UpdateFrom(item);
                UpdateMyTotal();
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

            var cartItem = _cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (cartItem == null) return;

            var popup = new AlternativesPopupPage(cartItem.ProductName, cartItem.Price, null, alts);
            await Navigation.PushModalAsync(popup, false);

            var selected = await popup.Result;
            if (selected == null) return;

            _cart.Remove(productId);
            _cart.Add(new ProductItemViewModel(new ProductItem
            {
                Id = selected.ProductId,
                Name = selected.Name ?? "",
                Price = selected.Price,
                Photo = selected.Photo,
                RegularPrice = null,
                Weight = null,
                WeightType = null,
                TypeOfPackaging = null,
                NumberInPackaging = null,
                Prices = new()
            }));

            await LoadAlternatives();
        }

        private async Task LoadFamilyAlternatives()
        {
            var productIds = _family.Items.Select(i => i.ProductId).ToList();
            if (!productIds.Any()) return;

            var result = await _api.GetAlternativesAsync(productIds);
            _familyAlternatives = result ?? new();

            foreach (var item in _family.Items)
            {
                if (!_familyAlternatives.TryGetValue(item.ProductId, out var alts)) continue;
                var vm = _familyVms.FirstOrDefault(v => v.ProductId == item.ProductId);
                if (vm != null)
                    vm.HasCheaperAlternative = alts.Any();
            }
        }

        private async void OnFamilySwapClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var productId = (int)btn.CommandParameter;

            if (!_familyAlternatives.TryGetValue(productId, out var alts) || !alts.Any())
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
            RefreshFamilyList();
            _ = LoadFamilyAlternatives();
        }

        private async void OnProductImageTapped(object sender, TappedEventArgs e)
        {
            if (_isShowingImage) return;
            if (e.Parameter is not int productId) return;

            _isShowingImage = true;
            try
            {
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
                    BackgroundColor = Color.FromArgb("#99000000"), TextColor = Colors.White,
                    CornerRadius = 20, WidthRequest = 40, HeightRequest = 40,
                    HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start,
                    Margin = new Thickness(0, 44, 16, 0)
                };
                var page = new ContentPage { BackgroundColor = Colors.Black };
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
            catch { _isShowingImage = false; }
        }

        private void OnClearClicked(object sender, EventArgs e) => _cart.Clear();

        private async void OnOptimizeClicked(object sender, EventArgs e)
        {
            if (!_cart.Items.Any())
            {
                await DisplayAlert("Prazna lista", "Dodaj proizvode u listu prvo.", "OK");
                return;
            }
            await Shell.Current.GoToAsync("//optimize");
        }

        // ── Familijska korpa ─────────────────────────────────────────────────

        private void OnFamilyCartChanged() =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                UpdateFamilyTabBadge();
                if (_isFamilyTab) RefreshFamilyList();
            });

        private void RefreshFamilyList()
        {
            UpdateFamilyPanelState();
            if (!_family.IsInFamily) { TotalLabel.Text = "0.00 €"; return; }

            var current = _family.Items.ToList();

            for (int i = _familyVms.Count - 1; i >= 0; i--)
            {
                if (!current.Any(c => c.Id == _familyVms[i].Id))
                    _familyVms.RemoveAt(i);
            }

            for (int i = 0; i < current.Count; i++)
            {
                var src = current[i];
                var existing = _familyVms.FirstOrDefault(v => v.Id == src.Id);
                if (existing != null)
                    existing.UpdateFrom(src);
                else
                    _familyVms.Insert(Math.Min(i, _familyVms.Count), new SharedCartItemDisplayVm(src));
            }

            UpdateFamilyTotal();
            UpdateFamilyTabBadge();
        }

        private void UpdateFamilyTotal()
        {
            var total = _family.Items.Sum(i => (i.Price ?? 0) * i.Quantity);
            if (_isFamilyTab) TotalLabel.Text = $"{total:F2} €";
        }

        private async void OnFamilyRefreshing(object sender, EventArgs e)
        {
            await _family.RefreshAsync();
            RefreshFamilyList();
            FamilyRefresher.IsRefreshing = false;
        }

        private void OnFamilyItemTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not SharedCartItemDisplayVm vm) return;
            if (!vm.IsMyItem) return;
            var expand = !vm.IsExpanded;
            foreach (var v in _familyVms) v.IsExpanded = false;
            vm.IsExpanded = expand;
        }

        private async void OnFamilyIncreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int itemId) return;
            var item = _family.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return;
            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity + step, 3);
            item.Quantity = newQty;
            var vm = _familyVms.FirstOrDefault(v => v.Id == itemId);
            vm?.UpdateFrom(item);
            UpdateFamilyTotal();
            await _family.UpdateQtyAsync(itemId, newQty, silent: true);
        }

        private async void OnFamilyDecreaseClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not int itemId) return;
            var item = _family.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return;
            var step = item.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(item.Quantity - step, 3);
            if (newQty <= 0)
            {
                bool confirm = await DisplayAlert("Obriši stavku", $"Ukloni {item.ProductName} iz korpe?", "Da", "Odustani");
                if (!confirm) return;
                var vm = _familyVms.FirstOrDefault(v => v.Id == itemId);
                if (vm != null) _familyVms.Remove(vm);
                await _family.RemoveAsync(itemId);
            }
            else
            {
                item.Quantity = newQty;
                var vm = _familyVms.FirstOrDefault(v => v.Id == itemId);
                vm?.UpdateFrom(item);
                UpdateFamilyTotal();
                await _family.UpdateQtyAsync(itemId, newQty, silent: true);
            }
        }

        private async void OnFamilyQuickQty(object sender, EventArgs e)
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
                bool confirm = await DisplayAlert("Obriši stavku", $"Ukloni {item.ProductName} iz korpe?", "Da", "Odustani");
                if (!confirm) return;
                _familyVms.Remove(vm);
                await _family.RemoveAsync(vm.Id);
            }
            else
            {
                item.Quantity = newQty;
                vm.UpdateFrom(item);
                UpdateFamilyTotal();
                await _family.UpdateQtyAsync(vm.Id, newQty, silent: true);
            }
        }

        private async void OnFamilyClearMineClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Obriši moje stavke", "Ukloniti sve tvoje stavke iz zajedničke korpe?", "Da", "Odustani");
            if (!ok) return;
            try
            {
                await _api.ClearMyFamilyCartItemsAsync();
                await _family.RefreshAsync();
                RefreshFamilyList();
            }
            catch (Exception ex) { await DisplayAlert("Greška", ex.Message, "OK"); }
        }

        private async void OnFamilyOptimizeClicked(object sender, EventArgs e)
        {
            if (!_family.Items.Any())
            {
                await DisplayAlert("Prazna korpa", "Zajednička korpa je prazna.", "OK");
                return;
            }
            await Shell.Current.GoToAsync("//optimize?mode=family");
        }

        private async void OnGoToSettingsClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//settings");
        }

        // ── Helper ───────────────────────────────────────────────────────────

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }
    }

    // ── VM za moju listu ─────────────────────────────────────────────────────

    public class MyCartItemDisplayVm : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private CartItem _src;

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

        public MyCartItemDisplayVm(CartItem src) => _src = src;

        public void UpdateFrom(CartItem src)
        {
            _src = src;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QuantityDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Price)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PriceDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasCheaperAlternative)));
        }

        public int ProductId => _src.ProductId;
        public string ProductName => _src.ProductName;
        public decimal? Price => _src.Price;
        public decimal Quantity => _src.Quantity;
        public bool NaMjeru => _src.NaMjeru;
        public bool IsNotNaMjeru => !_src.NaMjeru;
        public bool HasCheaperAlternative => _src.HasCheaperAlternative;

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
