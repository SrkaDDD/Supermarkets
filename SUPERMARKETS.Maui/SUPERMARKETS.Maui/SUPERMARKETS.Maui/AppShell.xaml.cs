using SUPERMARKETS.Maui.Controls;
using SUPERMARKETS.Maui.Pages;

namespace SUPERMARKETS.Maui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("splash", typeof(SplashPage));
            Routing.RegisterRoute("familyoptimize", typeof(FamilyOptimizePage));
            Routing.RegisterRoute("addcustomfridge", typeof(AddCustomFridgePage));
            Routing.RegisterRoute("familycart", typeof(SharedCartPage));
            Routing.RegisterRoute("productdetail", typeof(ProductDetailPage));
            Routing.RegisterRoute("register", typeof(RegisterPage));
            Routing.RegisterRoute("emailsent", typeof(EmailSentPage));
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await UpdateFridgeTabVisibility();
        }

        public async Task UpdateFridgeTabVisibility()
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            var isLoggedIn = !string.IsNullOrEmpty(token);

            FridgeTab.IsVisible = isLoggedIn;
            KuvarTab.IsVisible = isLoggedIn;
            FavoritesTab.IsVisible = isLoggedIn;

            var tabBar = FindCustomTabBar();
            tabBar?.SetFriziderVisible(isLoggedIn);
            tabBar?.SetKuvarVisible(isLoggedIn);
            tabBar?.SetOmiljeniVisible(isLoggedIn);
        }

        private Controls.CustomTabBar? FindCustomTabBar()
        {
            // CustomTabBar je u Shell.ItemTemplate ControlTemplate
            // Pronađi ga kroz visual tree
            return FindInVisualTree<Controls.CustomTabBar>(Current?.CurrentPage);
        }

        private T? FindInVisualTree<T>(Element? element) where T : Element
        {
            if (element == null) return null;
            if (element is T found) return found;

            if (element is IVisualTreeElement visual)
            {
                foreach (var child in visual.GetVisualChildren())
                {
                    var result = FindInVisualTree<T>(child as Element);
                    if (result != null) return result;
                }
            }
            return null;
        }
    }
}
