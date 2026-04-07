using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class RewardsPage : ContentPage
    {
        private readonly ApiService _api;
        private int _currentPoints = 0;

        public RewardsPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadPoints();
        }

        private async Task LoadPoints()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            PointsCard.IsVisible = false;
            ChefRewardCard.IsVisible = false;

            var result = await _api.GetPointsAsync();

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (result == null) return;

            _currentPoints = result.Total;
            PointsLabel.Text = _currentPoints.ToString();
            PointsCard.IsVisible = true;

            BuyChefButton.IsEnabled = _currentPoints >= 20;
            BuyChefButton.BackgroundColor = _currentPoints >= 20
                ? Color.FromArgb("#E63946")
                : Color.FromArgb("#888888");
            BuyChefButton.Text = _currentPoints >= 20
                ? "Kupi korišćenje"
                : $"Nedovoljno poena (imaš {_currentPoints}/20)";

            ChefRewardCard.IsVisible = true;
            ComingSoonHeader.IsVisible = true;
            ComingSoonCard.IsVisible = true;
        }

        private async void OnBuyChefClicked(object sender, EventArgs e)
        {
            if (_currentPoints < 20)
            {
                await DisplayAlert("Nedovoljno poena",
                    $"Imaš {_currentPoints} poena. Trebaš 20. Skeniraj još računa!", "OK");
                return;
            }

            bool confirm = await DisplayAlert("Potvrda",
                "Zamijeniš 20 poena za 1 korišćenje Šefa kuhinje?", "Da, kupi", "Odustani");
            if (!confirm) return;

            BuyChefButton.IsEnabled = false;
            BuyChefButton.Text = "Obrađujem...";

            var result = await _api.RedeemChefAsync();

            if (result == null || !result.Success)
            {
                await DisplayAlert("Greška",
                    result?.Message ?? "Nije moguće obraditi zahtjev. Pokušaj ponovo.", "OK");
                BuyChefButton.IsEnabled = true;
                BuyChefButton.Text = "Kupi korišćenje";
                return;
            }

            _currentPoints = result.NewTotal;
            PointsLabel.Text = _currentPoints.ToString();

            BuyChefButton.IsEnabled = _currentPoints >= 20;
            BuyChefButton.BackgroundColor = _currentPoints >= 20
                ? Color.FromArgb("#E63946")
                : Color.FromArgb("#888888");
            BuyChefButton.Text = _currentPoints >= 20
                ? "Kupi korišćenje"
                : $"Nedovoljno poena (imaš {_currentPoints}/20)";

            await DisplayAlert("Uspješno! 🎉",
                $"Dobio si 1 korišćenje Šefa kuhinje.\nPreostalo poena: {_currentPoints}",
                "Sjajno!");
        }
    }
}
