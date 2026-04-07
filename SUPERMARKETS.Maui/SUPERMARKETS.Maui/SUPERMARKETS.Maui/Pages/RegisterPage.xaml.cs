using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class RegisterPage : ContentPage
    {
        private readonly ApiService _api;

        public RegisterPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            var firstName = FirstNameEntry.Text?.Trim() ?? "";
            var lastName = LastNameEntry.Text?.Trim() ?? "";
            var username = UsernameEntry.Text?.Trim() ?? "";
            var email = EmailEntry.Text?.Trim() ?? "";
            var password = PasswordEntry.Text ?? "";
            var confirmPassword = ConfirmPasswordEntry.Text ?? "";

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ErrorLabel.Text = "Sva polja su obavezna.";
                ErrorLabel.IsVisible = true;
                return;
            }

            if (password != confirmPassword)
            {
                ErrorLabel.Text = "Lozinke se ne podudaraju.";
                ErrorLabel.IsVisible = true;
                return;
            }

            if (password.Length < 8)
            {
                ErrorLabel.Text = "Lozinka mora imati najmanje 8 karaktera.";
                ErrorLabel.IsVisible = true;
                return;
            }

            RegisterButton.IsEnabled = false;
            RegisterButton.Text = "Registracija...";
            ErrorLabel.IsVisible = false;

            try
            {
                var result = await _api.RegisterAsync(firstName, lastName, username, email, password);

                if (!string.IsNullOrEmpty(result.Error))
                {
                    ErrorLabel.Text = result.Error;
                    ErrorLabel.IsVisible = true;
                    return;
                }

                if (result.RequiresConfirmation)
                {
                    await Shell.Current.GoToAsync($"emailsent?email={Uri.EscapeDataString(email)}");
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = $"Greška: {ex.Message}";
                ErrorLabel.IsVisible = true;
            }
            finally
            {
                RegisterButton.IsEnabled = true;
                RegisterButton.Text = "Registruj se";
            }
        }

        private async void OnLoginTapped(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//login");
        }
    }
}
