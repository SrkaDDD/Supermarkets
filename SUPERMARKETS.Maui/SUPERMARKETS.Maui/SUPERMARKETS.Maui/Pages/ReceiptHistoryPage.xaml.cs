using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ReceiptHistoryPage : ContentPage
    {
        private readonly ApiService _api;

        public ReceiptHistoryPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadReceipts();
        }

        private async Task LoadReceipts()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            EmptyLabel.IsVisible = false;
            ListCard.IsVisible   = false;

            var receipts = await _api.GetReceiptsAsync();

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (receipts == null || receipts.Count == 0)
            {
                EmptyLabel.IsVisible = true;
                return;
            }

            ReceiptList.Children.Clear();
            ListCard.IsVisible = true;

            for (int i = 0; i < receipts.Count; i++)
            {
                var r = receipts[i];
                var row = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    Padding = new Thickness(16, 14)
                };

                var icon = new Label
                {
                    Text = "🧾",
                    FontSize = 22,
                    VerticalOptions = LayoutOptions.Center
                };

                var info = new VerticalStackLayout { Margin = new Thickness(12, 0), Spacing = 2 };
                info.Add(new Label
                {
                    Text = r.SellerName ?? "Nepoznata prodavnica",
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = (Color)Application.Current!.Resources["AppTextPrimary"]
                });
                var totalStr = r.TotalAmount.HasValue
                    ? $" · {r.TotalAmount:F2} €"
                    : "";
                info.Add(new Label
                {
                    Text = $"{r.ScannedAt:dd.MM.yyyy} · {r.ItemCount} stavki{totalStr}",
                    FontSize = 12,
                    TextColor = (Color)Application.Current!.Resources["AppTextHint"]
                });

                var chevron = new Label
                {
                    Text = "›",
                    FontSize = 20,
                    TextColor = (Color)Application.Current!.Resources["AppTextHint"],
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(info, 1);
                Grid.SetColumn(chevron, 2);

                row.Children.Add(icon);
                row.Children.Add(info);
                row.Children.Add(chevron);

                // Tap → detail
                var receipt = r;
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (s, e) =>
                {
                    if (string.IsNullOrEmpty(receipt.Iic)) return;
                    await Navigation.PushAsync(new ReceiptDetailPage(
                        _api, receipt.Iic, receipt.SellerName,
                        receipt.ScannedAt, receipt.TotalAmount));
                };
                row.GestureRecognizers.Add(tap);

                ReceiptList.Children.Add(row);

                if (i < receipts.Count - 1)
                    ReceiptList.Children.Add(new BoxView
                    {
                        Color = (Color)Application.Current!.Resources["AppBorder"],
                        HeightRequest = 1,
                        Margin = new Thickness(16, 0)
                    });
            }
        }
    }
}
