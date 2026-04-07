namespace SUPERMARKETS.Maui.Controls
{
    public partial class CustomTabBar : ContentView
    {
        // Trenutno aktivna ruta
        private string _activeRoute = "products";

        public CustomTabBar()
        {
            InitializeComponent();
            Shell.Current.Navigated += OnShellNavigated;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object? sender, EventArgs e)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            var isLoggedIn = !string.IsNullOrEmpty(token);
            TabFrizider.IsVisible = isLoggedIn;
            TabKuvar.IsVisible = isLoggedIn;
            TabOmiljeni.IsVisible = isLoggedIn;
        }

        // Automatski prati navigaciju i updatuje active tab
        private void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
        {
            var route = e.Current?.Location?.ToString() ?? "";

            if (route.Contains("products"))          SetActive("products");
            else if (route.Contains("shoppinglist")) SetActive("shoppinglist");
            else if (route.Contains("optimize"))     SetActive("optimize");
            else if (route.Contains("scan"))         SetActive("scan");
            else if (route.Contains("kuvar"))        SetActive("kuvar");
            else if (route.Contains("fridge"))       SetActive("fridge");
            else if (route.Contains("favorites"))    SetActive("favorites");
            else if (route.Contains("settings"))     SetActive("settings");
        }

        public void SetActive(string route)
        {
            _activeRoute = route;

            var hint = GetAppColor("AppTextHint");
            var active = Color.FromArgb("#E63946");

            // Reset svih tabova
            IcoProizvodi.TextColor   = hint; LblProizvodi.TextColor   = hint;
            IcoLista.TextColor       = hint; LblLista.TextColor       = hint;
            IcoUsteda.TextColor      = hint; LblUsteda.TextColor      = hint;
            IcoSkeniraj.TextColor    = hint; LblSkeniraj.TextColor    = hint;
            IcoOmiljeni.TextColor    = hint; LblOmiljeni.TextColor    = hint;
            IcoFrizider.TextColor    = hint; LblFrizider.TextColor    = hint;
            IcoKuvar.TextColor       = hint; LblKuvar.TextColor       = hint;
            IcoPodesavanja.TextColor = hint; LblPodesavanja.TextColor = hint;

            // Aktiviraj odgovarajući tab
            switch (route)
            {
                case "products":
                    IcoProizvodi.TextColor = active; LblProizvodi.TextColor = active; break;
                case "shoppinglist":
                    IcoLista.TextColor = active; LblLista.TextColor = active; break;
                case "optimize":
                    IcoUsteda.TextColor = active; LblUsteda.TextColor = active; break;
                case "scan":
                    IcoSkeniraj.TextColor = active; LblSkeniraj.TextColor = active; break;
                case "favorites":
                    IcoOmiljeni.TextColor = active; LblOmiljeni.TextColor = active; break;
                case "fridge":
                    IcoFrizider.TextColor = active; LblFrizider.TextColor = active; break;
                case "kuvar":
                    IcoKuvar.TextColor = active; LblKuvar.TextColor = active; break;
                case "settings":
                    IcoPodesavanja.TextColor = active; LblPodesavanja.TextColor = active; break;
            }
        }

        public void SetFriziderVisible(bool visible)
        {
            TabFrizider.IsVisible = visible;
        }

        public void SetKuvarVisible(bool visible)
        {
            TabKuvar.IsVisible = visible;
        }

        public void SetOmiljeniVisible(bool visible)
        {
            TabOmiljeni.IsVisible = visible;
        }

        // ── Tap handlers ─────────────────────────────────────────────────────

        private async void OnProizvodiTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//products");

        private async void OnListaTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//shoppinglist");

        private async void OnUstedaTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//optimize");

        private async void OnSkenirajTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//scan");

        private async void OnFriziderTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//fridge");

        private async void OnKuvarTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//kuvar");

        private async void OnOmiljeniTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//favorites");

        private async void OnPodesavanjaTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//settings");

        // ── Helper ───────────────────────────────────────────────────────────

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true
                && val is Color c)
                return c;
            return Colors.Gray;
        }
    }
}
