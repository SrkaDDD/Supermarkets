using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ReceiptDetailPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly string _iic;
        private readonly string? _sellerName;
        private readonly DateTime _scannedAt;
        private readonly decimal? _totalAmount;

        public ReceiptDetailPage(ApiService api, string iic, string? sellerName, DateTime scannedAt, decimal? totalAmount)
        {
            InitializeComponent();
            _api         = api;
            _iic         = iic;
            _sellerName  = sellerName;
            _scannedAt   = scannedAt;
            _totalAmount = totalAmount;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDetail();
        }

        private async Task LoadDetail()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            SellerLabel.Text = _sellerName ?? "Nepoznata prodavnica";
            DateLabel.Text   = _scannedAt.ToString("dd.MM.yyyy HH:mm");

            var detail = await _api.GetReceiptItemsAsync(_iic);

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            HeaderCard.IsVisible = true;

            if (detail == null || detail.Items.Count == 0)
            {
                EmptyLabel.IsVisible = true;
                return;
            }

            // Stavke
            ItemsHeader.Text      = $"STAVKE ({detail.Items.Count})";
            ItemsHeader.IsVisible = true;
            ItemsCard.IsVisible   = true;
            ItemsList.Children.Clear();

            for (int i = 0; i < detail.Items.Count; i++)
            {
                var item     = detail.Items[i];
                var kolicina  = item.Kolicina ?? 1m;
                var ukupno    = item.CijenaUkupno ?? (item.CijenaPoKomadu * kolicina);
                var jedinica  = item.JedinicaMjere?.ToLower() ?? (kolicina != Math.Floor(kolicina) ? "kg" : "kom");

                // Količina tekst: "2 kom", "1.340 kg", "500 g", "0.350 kg"
                string kolText;
                if (jedinica == "kg")
                    kolText = $"{kolicina:0.###} kg";
                else if (jedinica == "g")
                    kolText = $"{kolicina:0.###} g";
                else if (jedinica == "l")
                    kolText = $"{kolicina:0.###} l";
                else if (jedinica == "ml")
                    kolText = $"{kolicina:0.###} ml";
                else
                    kolText = kolicina == 1 ? "1 kom" : $"{(int)kolicina} kom";

                var row = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    Padding = new Thickness(16, 12)
                };

                // Lijevo: naziv + detalji
                var leftStack = new VerticalStackLayout { Spacing = 2 };
                leftStack.Add(new Label
                {
                    Text           = item.Naziv ?? "",
                    FontSize       = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor      = (Color)Application.Current!.Resources["AppTextPrimary"]
                });
                leftStack.Add(new Label
                {
                    Text      = $"{kolText}  ×  {item.CijenaPoKomadu:F2} €",
                    FontSize  = 12,
                    TextColor = (Color)Application.Current!.Resources["AppTextHint"]
                });

                // Desno: ukupna cijena
                var priceLabel = new Label
                {
                    Text            = $"{ukupno:F2} €",
                    FontSize        = 14,
                    FontAttributes  = FontAttributes.Bold,
                    TextColor       = (Color)Application.Current!.Resources["AppTextPrimary"],
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.End
                };
                Grid.SetColumn(priceLabel, 1);

                row.Children.Add(leftStack);
                row.Children.Add(priceLabel);
                ItemsList.Children.Add(row);

                if (i < detail.Items.Count - 1)
                    ItemsList.Children.Add(new BoxView
                    {
                        Color         = (Color)Application.Current!.Resources["AppBorder"],
                        HeightRequest = 1,
                        Margin        = new Thickness(16, 0)
                    });
            }

            // Ukupno — koristi TotalAmount sa servera ako postoji, inače sumiramo
            var total = detail.TotalAmount
                ?? _totalAmount
                ?? detail.Items.Sum(it => it.CijenaUkupno ?? (it.CijenaPoKomadu * (it.Kolicina ?? 1m)));

            TotalLabel.Text    = $"{total:F2} €";
            TotalCard.IsVisible = true;
        }
    }
}
