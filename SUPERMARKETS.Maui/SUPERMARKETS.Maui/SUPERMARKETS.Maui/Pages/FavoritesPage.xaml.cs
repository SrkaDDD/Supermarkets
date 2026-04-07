using SUPERMARKETS.Maui.Services;
using System.Collections.ObjectModel;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class FavoritesPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly ShoppingCartService _cart;
        private readonly FamilyCartService _familyCart;
        private ObservableCollection<ProductItemViewModel> _products = new();

        public FavoritesPage(ApiService api, ShoppingCartService cart, FamilyCartService familyCart)
        {
            InitializeComponent();
            _api = api;
            _cart = cart;
            _familyCart = familyCart;
        }

        protected override bool OnBackButtonPressed()
        {
            Shell.Current.GoToAsync("//products");
            return true;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadFavorites();
        }

        private async Task LoadFavorites()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            var items = await _api.GetFavoritesAsync();

            _products = new ObservableCollection<ProductItemViewModel>(
                items.Select(p =>
                {
                    var vm = new ProductItemViewModel(p);
                    vm.IsFavorite = true;
                    var cartQty = _cart.Items.FirstOrDefault(c => c.ProductId == p.Id)?.Quantity ?? 0;
                    vm.CartQuantity = cartQty;
                    return vm;
                })
            );

            FavCollection.ItemsSource = _products;

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            await LoadFavorites();
            RefreshView.IsRefreshing = false;
        }

        private async void OnProductCardTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is ProductItemViewModel vm)
                await Shell.Current.GoToAsync($"productdetail?id={vm.Id}");
        }

        private async void OnFavoriteTapped(object sender, TappedEventArgs e)
        {
            var vm = e.Parameter as ProductItemViewModel;
            if (vm == null) return;

            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna", "Prijavite se da biste koristili omiljene proizvode.", "OK");
                return;
            }
            _api.SetToken(token);

            var result = await _api.ToggleFavoriteAsync(vm.Id);
            if (result == null) return;

            if (!result.Value)
            {
                // Removed from favorites — remove from this list
                _products.Remove(vm);
            }
        }

        private void OnAddToCartClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is ProductItemViewModel product)
            {
                _cart.Add(product);
                var addStep = product.NaMjeru ? 0.1m : 1m;
                product.CartQuantity = Math.Round(product.CartQuantity + addStep, 3);
            }
        }

        private void OnRemoveOneClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is ProductItemViewModel product)
            {
                if (product.CartQuantity <= 0) return;
                var remStep = product.NaMjeru ? 0.1m : 1m;
                var newQty = Math.Round(product.CartQuantity - remStep, 3);
                if (newQty <= 0)
                {
                    product.CartQuantity = 0;
                    _cart.Remove(product.Id);
                }
                else
                {
                    product.CartQuantity = newQty;
                    _cart.DecreaseQuantity(product.Id);
                }
            }
        }

        private async void OnAddToFamilyCartClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not ProductItemViewModel product)
                return;

            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna", "Moraš biti prijavljen da koristiš familijsku korpu.", "OK");
                return;
            }

            if (!_familyCart.IsInFamily)
            {
                bool goToFamily = await DisplayAlert("Nisi u grupi",
                    "Nisi član familijske grupe. Idi na stranicu Familija da napraviš ili se pridružiš grupi?",
                    "Da", "Odustani");
                if (goToFamily)
                    await Shell.Current.GoToAsync("//family");
                return;
            }

            var originalText = btn.Text;
            btn.IsEnabled = false;

            var success = await _familyCart.AddAsync(
                product.Id,
                product.Name ?? "",
                product.Price,
                product.Photo);

            if (success)
            {
                btn.Text = "✓";
                btn.TextColor = Color.FromArgb("#4caf50");
                await Task.Delay(900);
                btn.Text = originalText;
                btn.TextColor = (Color)Application.Current!.Resources["AppTextSecondary"];
            }
            else
            {
                await DisplayAlert("Greška", "Nije moguće dodati u zajedničku korpu.", "OK");
            }

            btn.IsEnabled = true;
        }
    }
}
