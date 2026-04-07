using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class PointsPage : ContentPage
    {
        private readonly ApiService _api;

        public PointsPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadPoints();
        }

        private async void OnRewardsClicked(object sender, EventArgs e)
            => await Navigation.PushAsync(new RewardsPage(_api));

        private async Task LoadPoints()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            var result = await _api.GetPointsAsync();

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (result == null) return;

            TotalLabel.Text = result.Total.ToString();
            TotalCard.IsVisible = true;

            if (result.History.Count == 0)
            {
                EmptyLabel.IsVisible = true;
                return;
            }

            HistoryHeader.IsVisible = true;
            HistoryCard.IsVisible   = true;
            HistoryList.Children.Clear();

            for (int i = 0; i < result.History.Count; i++)
            {
                var item = result.History[i];
                var sourceText = item.Source switch
                {
                    "receipt_scan" => "Skeniran račun",
                    "redeem"       => "Korišćeni poeni",
                    _              => item.Source
                };

                var row = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    Padding = new Thickness(16, 12)
                };

                var info = new VerticalStackLayout { Spacing = 2 };
                info.Add(new Label
                {
                    Text     = sourceText,
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = (Color)Application.Current!.Resources["AppTextPrimary"]
                });
                info.Add(new Label
                {
                    Text     = item.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
                    FontSize = 12,
                    TextColor = (Color)Application.Current!.Resources["AppTextHint"]
                });

                var pointsLabel = new Label
                {
                    Text      = $"+{item.Points}",
                    FontSize  = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#4CAF50"),
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(pointsLabel, 1);

                row.Children.Add(info);
                row.Children.Add(pointsLabel);
                HistoryList.Children.Add(row);

                if (i < result.History.Count - 1)
                    HistoryList.Children.Add(new BoxView
                    {
                        Color = (Color)Application.Current!.Resources["AppBorder"],
                        HeightRequest = 1,
                        Margin = new Thickness(16, 0)
                    });
            }
        }
    }
}
