using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class LoginPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly IAppleSignInService _apple;
        private const string GoogleWebClientId = "984221709746-a8tm0kbkihfdtiph1bfst6d8t7ed8j1p.apps.googleusercontent.com";

        public LoginPage(ApiService api, IAppleSignInService apple)
        {
            InitializeComponent();
            _api = api;
            _apple = apple;
        }

        private async Task NavigateAfterLogin(string token, string firstName)
        {
            await SecureStorage.SetAsync("jwt_token", token);
            await SecureStorage.SetAsync("user_name", firstName);
            _api.SetToken(token);

            // ← DODAJ OVO
            if (Shell.Current is AppShell appShell)
                await appShell.UpdateFridgeTabVisibility();

            // Ako ima pending frižider stavke — idi na scan koji će ih pokupiti
            if (AppState.HasPendingFridge)
                await Shell.Current.GoToAsync("//scan");
            else
            {
                var redirect = await SecureStorage.GetAsync("redirect_after_login");
                await SecureStorage.SetAsync("redirect_after_login", "");
                await Shell.Current.GoToAsync(redirect == "optimize" ? "//optimize" : "//products");
            }
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            var existingToken = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(existingToken))
            {
                _api.SetToken(existingToken);
                await NavigateAfterLogin(existingToken,
                    await SecureStorage.GetAsync("user_name") ?? "");
                return;
            }

            if (string.IsNullOrWhiteSpace(EmailEntry.Text) ||
                string.IsNullOrWhiteSpace(PasswordEntry.Text))
            {
                ErrorLabel.Text = "Unesite email i lozinku.";
                ErrorLabel.IsVisible = true;
                return;
            }

            LoginButton.IsEnabled = false;
            LoginButton.Text = "Prijava...";
            ErrorLabel.IsVisible = false;

            try
            {
                var result = await _api.LoginAsync(
                    EmailEntry.Text.Trim(),
                    PasswordEntry.Text);

                if (result != null)
                    await NavigateAfterLogin(result.Token, result.User.FirstName);
                else
                {
                    ErrorLabel.Text = "Pogrešan email ili lozinka.";
                    ErrorLabel.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = ex.Message + " | " + ex.InnerException?.Message;
                ErrorLabel.IsVisible = true;
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Text = "Prijavi se";
            }
        }

        private async void OnGoogleLoginClicked(object sender, TappedEventArgs e)
        {
            var existingToken = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(existingToken))
            {
                _api.SetToken(existingToken);
                await NavigateAfterLogin(existingToken,
                    await SecureStorage.GetAsync("user_name") ?? "");
                return;
            }

            try
            {
                ErrorLabel.IsVisible = false;

                // Provjeri pending PRIJE otvaranja browsera i proslijedi kao state
                var pending = await SecureStorage.GetAsync("pending_navigation") ?? "";

                var authUrl = new Uri(
                    $"https://accounts.google.com/o/oauth2/v2/auth?" +
                    $"client_id={GoogleWebClientId}" +
                    $"&redirect_uri=https://api.napopustu.me/api/auth/google/callback" +
                    $"&response_type=code" +
                    $"&scope=openid%20email%20profile" +
                    $"&access_type=offline" +
                    $"&state={Uri.EscapeDataString(pending)}");

                var callbackUrl = new Uri("com.cybrdynesystems.napopustu://oauth");

                var authResult = await WebAuthenticator.AuthenticateAsync(
                    authUrl, callbackUrl);

                // DEBUG: prikaži sve properties da vidimo šta API vraća
                var allProps = string.Join(", ", authResult.Properties.Select(kv => $"{kv.Key}={kv.Value}"));
                System.Diagnostics.Debug.WriteLine($"[GOOGLE] Properties: {allProps}");

                if (authResult.Properties.ContainsKey("error"))
                {
                    var errorDetail = authResult.Properties["error"];
                    var detail = authResult.Properties.GetValueOrDefault("detail", "");
                    ErrorLabel.Text = $"Google greška: {errorDetail}\n{detail}";
                    ErrorLabel.IsVisible = true;
                    return;
                }

                if (!authResult.Properties.ContainsKey("token"))
                {
                    ErrorLabel.Text = $"Nema tokena. Dobijene vrijednosti: {allProps}";
                    ErrorLabel.IsVisible = true;
                    return;
                }

                var token = authResult.Properties["token"];
                var firstName = Uri.UnescapeDataString(
                    authResult.Properties.GetValueOrDefault("firstName", ""));

                // Provjeri da li server vratio pending iz state parametra
                var returnedPending = Uri.UnescapeDataString(
                    authResult.Properties.GetValueOrDefault("pending", ""));

                if (!string.IsNullOrEmpty(returnedPending))
                    await SecureStorage.SetAsync("pending_navigation", returnedPending);

                if (!string.IsNullOrEmpty(token))
                    await NavigateAfterLogin(token, firstName);
                else
                {
                    ErrorLabel.Text = "Google prijava nije uspjela.";
                    ErrorLabel.IsVisible = true;
                }
            }
            catch (TaskCanceledException)
            {
                // Korisnik zatvorio browser
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = $"Greška: {ex.Message}";
                ErrorLabel.IsVisible = true;
            }
        }

        private async void OnAppleLoginClicked(object sender, TappedEventArgs e)
        {
            if (!_apple.IsSupported) return;

            var existingToken = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(existingToken))
            {
                _api.SetToken(existingToken);
                await NavigateAfterLogin(existingToken,
                    await SecureStorage.GetAsync("user_name") ?? "");
                return;
            }

            try
            {
                ErrorLabel.IsVisible = false;
                var appleResult = await _apple.SignInAsync();
                if (appleResult == null) return; // user cancelled

                var result = await _api.AppleLoginAsync(
                    appleResult.IdentityToken,
                    appleResult.Email,
                    appleResult.GivenName,
                    appleResult.FamilyName);

                if (result != null)
                    await NavigateAfterLogin(result.Token, result.User.FirstName);
                else
                {
                    ErrorLabel.Text = "Apple prijava nije uspjela.";
                    ErrorLabel.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = $"Greška: {ex.Message}";
                ErrorLabel.IsVisible = true;
            }
        }

        private async void OnRegisterTapped(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("register");
        }
    }
}
