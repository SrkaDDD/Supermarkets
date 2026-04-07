using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class SettingsPage : ContentPage
    {
        private readonly ThemeService _theme;
        private readonly ApiService _api;
        private readonly FamilyCartService _family;
        private readonly ShoppingCartService _cart;

        private const string PrefRadius  = "filter_radius_km";
        private const string PrefSellers = "filter_seller_ids";

        public SettingsPage(ThemeService theme, ApiService api, FamilyCartService family, ShoppingCartService cart)
        {
            InitializeComponent();
            _theme = theme;
            _api   = api;
            _family = family;
            _cart = cart;
            UpdateThemeLabel();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await UpdateLoginState();
            LoadRadiusPreference();
            UpdateThemeLabel();
        }

        // ── Login state ───────────────────────────────────────────────────

        private async Task UpdateLoginState()
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            var isLoggedIn = !string.IsNullOrEmpty(token);

            LoggedInCard.IsVisible       = isLoggedIn;
            LoggedOutCard.IsVisible      = !isLoggedIn;
            UserNavSection.IsVisible     = isLoggedIn;
            AccountDangerSection.IsVisible = isLoggedIn;

            if (isLoggedIn)
            {
                var name = await SecureStorage.GetAsync("user_name");
                UserNameLabel.Text = string.IsNullOrEmpty(name) ? "Korisnik" : name;

                await _family.RefreshAsync();
                UpdateFamilyStatus();
                _ = LoadPointsBadge();
            }
        }

        private void UpdateFamilyStatus()
        {
            if (_family.IsInFamily && _family.CurrentGroup != null)
            {
                var count = _family.CurrentGroup.Members.Count;
                FamilyStatusLabel.Text = $"{_family.CurrentGroup.Name} · {count} članova";
                FamilyStatusLabel.TextColor = Color.FromArgb("#4CAF50");
            }
            else
            {
                FamilyStatusLabel.Text = "Nisi u grupi";
                if (Application.Current?.Resources.TryGetValue("AppTextHint", out var c) == true && c is Color color)
                    FamilyStatusLabel.TextColor = color;
            }
        }

        private async Task LoadPointsBadge()
        {
            var result = await _api.GetPointsAsync();
            if (result != null)
                PointsBadge.Text = $"{result.Total} bodova";
        }

        // ── Radius ────────────────────────────────────────────────────────

        private void LoadRadiusPreference()
        {
            var saved = Preferences.Get(PrefRadius, 10.0);
            RadiusSlider.Value = saved;
            UpdateRadiusLabel(saved);
        }

        private void OnRadiusChanged(object sender, ValueChangedEventArgs e)
        {
            var steps = new[] { 1.0, 2.0, 5.0, 10.0, 15.0, 20.0 };
            var snapped = steps.OrderBy(s => Math.Abs(s - e.NewValue)).First();
            if (Math.Abs(RadiusSlider.Value - snapped) > 0.01)
                RadiusSlider.Value = snapped;
            Preferences.Set(PrefRadius, snapped);
            UpdateRadiusLabel(snapped);
        }

        private void UpdateRadiusLabel(double km) =>
            RadiusLabel.Text = $"{(int)km} km";

        // ── Theme label ───────────────────────────────────────────────────

        private void UpdateThemeLabel()
        {
            ThemeLabel.Text = _theme.CurrentTheme switch
            {
                Services.AppTheme.Dark  => "Tamna",
                Services.AppTheme.Brand => "Brand",
                _                       => "Svijetla"
            };
        }

        // ── Navigation ────────────────────────────────────────────────────

        private async void OnProfileTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new ProfilePage(_api));

        private async void OnHealthTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new HealthPage(_api));

        private async void OnPointsTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new PointsPage(_api));

        private async void OnReceiptHistoryTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new ReceiptHistoryPage(_api));

        private async void OnFavoritesTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new FavoritesPage(_api, _cart, _family));

        private async void OnFamilyTapped(object sender, TappedEventArgs e) =>
            await Shell.Current.GoToAsync("//family");

        private async void OnSellersTapped(object sender, TappedEventArgs e) =>
            await Navigation.PushAsync(new SellersPage(_api));

        private async void OnThemeTapped(object sender, TappedEventArgs e)
        {
            await Navigation.PushAsync(new ThemePage(_theme));
        }

        // ── Login/Logout ──────────────────────────────────────────────────

        private async void OnLoginClicked(object sender, EventArgs e) =>
            await Shell.Current.GoToAsync("//login");

        private async void OnPrivacyPolicyTapped(object sender, TappedEventArgs e)
        {
            await Launcher.OpenAsync("https://napopustu.me/privacy");
        }

        private async void OnDeleteAccountTapped(object sender, TappedEventArgs e)
        {
            bool confirm = await DisplayAlert(
                "Obriši nalog",
                "Ovo će trajno obrisati tvoj nalog i sve podatke. Ova akcija se ne može poništiti.",
                "Obriši nalog", "Odustani");
            if (!confirm) return;

            try
            {
                var deleted = await _api.DeleteAccountAsync();
                if (deleted)
                {
                    SecureStorage.Remove("jwt_token");
                    SecureStorage.Remove("user_name");
                    if (Shell.Current is AppShell appShell)
                        await appShell.UpdateFridgeTabVisibility();
                    await UpdateLoginState();
                    await Shell.Current.GoToAsync("//products");
                    await DisplayAlert("Gotovo", "Tvoj nalog je obrisan.", "OK");
                }
                else
                {
                    await DisplayAlert("Greška", "Brisanje naloga nije uspjelo. Pokušaj ponovo.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Odjava",
                "Jesi li siguran da se želiš odjaviti?",
                "Da, odjavi se", "Odustani");
            if (!confirm) return;

            SecureStorage.Remove("jwt_token");
            SecureStorage.Remove("user_name");

            if (Shell.Current is AppShell appShell)
                await appShell.UpdateFridgeTabVisibility();

            await UpdateLoginState();
            await Shell.Current.GoToAsync("//products");
        }

        // ── Static helpers (used by other pages) ─────────────────────────

        public static List<int> GetSavedSellerIds()
        {
            var saved = Preferences.Get(PrefSellers, "");
            if (string.IsNullOrEmpty(saved)) return new();
            return saved.Split(',')
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();
        }

        public static double GetSavedRadius() => Preferences.Get(PrefRadius, 10.0);
    }
}
