using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class SellersPage : ContentPage
    {
        private readonly ApiService _api;
        private const string PrefSellers = "filter_seller_ids";

        public SellersPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadSellers();
        }

        private async Task LoadSellers()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            try
            {
                var sellers = await _api.GetSellersAsync() ?? new();
                var savedIds = GetSavedSellerIds();
                SellersContainer.Children.Clear();

                for (int i = 0; i < sellers.Count; i++)
                {
                    var seller = sellers[i];
                    var isSelected = !savedIds.Any() || savedIds.Contains(seller.Id);

                    var row = new Grid
                    {
                        ColumnDefinitions =
                        {
                            new ColumnDefinition { Width = GridLength.Star },
                            new ColumnDefinition { Width = GridLength.Auto }
                        },
                        Padding = new Thickness(16, 14)
                    };

                    var nameLabel = new Label
                    {
                        Text = seller.Name,
                        FontSize = 14,
                        TextColor = (Color)Application.Current!.Resources["AppTextPrimary"],
                        VerticalOptions = LayoutOptions.Center
                    };

                    var toggle = new Switch
                    {
                        IsToggled    = isSelected,
                        OnColor      = Color.FromArgb("#E63946"),
                        ThumbColor   = Colors.White,
                        AutomationId = seller.Id.ToString(),
                        VerticalOptions = LayoutOptions.Center
                    };
                    toggle.Toggled += (s, e) => SaveSellerPreferences();
                    Grid.SetColumn(toggle, 1);
                    row.Children.Add(nameLabel);
                    row.Children.Add(toggle);
                    SellersContainer.Children.Add(row);

                    if (i < sellers.Count - 1)
                        SellersContainer.Children.Add(new BoxView
                        {
                            Color = (Color)Application.Current!.Resources["AppBorder"],
                            HeightRequest = 1,
                            Margin = new Thickness(16, 0)
                        });
                }
            }
            catch { }
            finally
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            }
        }

        private void SaveSellerPreferences()
        {
            var selectedIds = SellersContainer.Children
                .OfType<Grid>()
                .SelectMany(g => g.Children.OfType<Switch>())
                .Where(sw => sw.IsToggled)
                .Select(sw => sw.AutomationId)
                .Where(id => int.TryParse(id, out _))
                .Select(int.Parse)
                .ToList();

            Preferences.Set(PrefSellers, string.Join(",", selectedIds));
        }

        private static List<int> GetSavedSellerIds()
        {
            var saved = Preferences.Get(PrefSellers, "");
            if (string.IsNullOrEmpty(saved)) return new();
            return saved.Split(',')
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();
        }
    }
}
