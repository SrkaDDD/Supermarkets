using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    [QueryProperty(nameof(Email), "email")]
    public partial class EmailSentPage : ContentPage
    {
        private readonly ApiService _api;
        private string _email = "";

        public string Email
        {
            get => _email;
            set
            {
                _email = Uri.UnescapeDataString(value ?? "");
            }
        }

        public EmailSentPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//login");
        }

        private async void OnResendClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_email)) return;

            ResendButton.IsEnabled = false;
            try
            {
                await _api.ResendConfirmationAsync(_email);
                ResendLabel.Text = "Link je ponovo poslan!";
                ResendLabel.IsVisible = true;
            }
            catch
            {
                ResendLabel.Text = "Greška pri slanju. Pokušaj ponovo.";
                ResendLabel.IsVisible = true;
            }
            finally
            {
                ResendButton.IsEnabled = true;
            }
        }
    }
}
