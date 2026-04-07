using FFImageLoading.Maui;
using SUPERMARKETS.Maui.Services;
using System.Diagnostics;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class SplashPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly ProductPreloadService _preload;

        public SplashPage(ApiService api, ProductPreloadService preload)
        {
            InitializeComponent();
            _api = api;
            _preload = preload;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            var sw = Stopwatch.StartNew();

            try
            {
                // Postavi punoljetnost iz profila ako je korisnik ulogovan
                var token = await SecureStorage.GetAsync("jwt_token");
                if (!string.IsNullOrEmpty(token))
                {
                    var profile = await _api.GetProfileAsync();
                    AppState.SetAgeFromProfile(profile?.DateOfBirth);
                }

                var response = await _api.GetProductsAsync(1);

                if (response != null)
                {
                    _preload.Page1 = response;

                    // Kreiraj preload kontejner — Opacity=0 znači nevidljiv ali se slike RENDERUJU
                    var preloadContainer = new FlexLayout
                    {
                        Opacity = 0,
                        InputTransparent = true,
                        Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap
                    };

                    foreach (var item in response.Data.Take(12))
                    {
                        preloadContainer.Children.Add(new CachedImage
                        {
                            Source = $"https://api.napopustu.me/api/product/{item.Id}/photo",
                            DownsampleWidth = 220,
                            HeightRequest = 110,
                            WidthRequest = 110
                        });
                    }

                    if (Content is Grid grid)
                        grid.Add(preloadContainer);
                }
            }
            catch
            {
                // API greška — ProductsPage će sam pozvati API
            }

            // Minimum 3500ms splash — daj slikama vremena da se dekoduju u pozadini
            var remaining = 3500 - (int)sw.ElapsedMilliseconds;
            if (remaining > 0)
                await Task.Delay(remaining);

            await Shell.Current.GoToAsync("//products");
        }
    }
}
