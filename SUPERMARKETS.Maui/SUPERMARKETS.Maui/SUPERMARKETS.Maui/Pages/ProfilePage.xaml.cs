using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ProfilePage : ContentPage
    {
        private readonly ApiService _api;

        private static readonly string[] MontenegroGradovi =
        {
            "Podgorica", "Nikšić", "Bijelo Polje", "Bar", "Berane",
            "Herceg Novi", "Budva", "Cetinje", "Pljevlja", "Tivat",
            "Rožaje", "Kotor", "Ulcinj", "Danilovgrad", "Mojkovac",
            "Kolašin", "Plav", "Žabljak", "Šavnik", "Plužine",
            "Andrijevica", "Petnjica", "Gusinje", "Tuzi", "Zeta"
        };

        public ProfilePage(ApiService api)
        {
            InitializeComponent();
            _api = api;

            foreach (var grad in MontenegroGradovi)
                CityPicker.Items.Add(grad);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadProfile();
        }

        private async Task LoadProfile()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            FormSection.IsVisible = false;

            var profile = await _api.GetProfileAsync();

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (profile == null)
            {
                await DisplayAlert("Greška", "Nije moguće učitati profil.", "OK");
                return;
            }

            FirstNameEntry.Text = profile.FirstName ?? "";
            LastNameEntry.Text  = profile.LastName  ?? "";
            EmailLabel.Text     = profile.Email     ?? "";
            PhoneEntry.Text     = profile.Phone     ?? "";
            AddressEntry.Text   = profile.Address   ?? "";
            PostalEntry.Text    = profile.PostalCode ?? "";

            if (DateOnly.TryParse(profile.DateOfBirth, out var dob))
                DobPicker.Date = dob.ToDateTime(TimeOnly.MinValue);

            AppState.SetAgeFromProfile(profile.DateOfBirth);

            if (!string.IsNullOrEmpty(profile.City))
            {
                var idx = CityPicker.Items.IndexOf(profile.City);
                if (idx >= 0)
                {
                    CityPicker.SelectedIndex = idx;
                }
                else
                {
                    CityPicker.Items.Add(profile.City);
                    CityPicker.SelectedIndex = CityPicker.Items.Count - 1;
                }
            }

            FormSection.IsVisible = true;
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            var selectedCity = CityPicker.SelectedIndex >= 0
                ? CityPicker.Items[CityPicker.SelectedIndex]
                : null;

            var dto = new UserProfileDto
            {
                FirstName  = FirstNameEntry.Text?.Trim(),
                LastName   = LastNameEntry.Text?.Trim(),
                Phone      = PhoneEntry.Text?.Trim(),
                Address    = AddressEntry.Text?.Trim(),
                City        = selectedCity,
                PostalCode  = PostalEntry.Text?.Trim(),
                DateOfBirth = DobPicker.Date.ToString("yyyy-MM-dd")
            };

            var ok = await _api.UpdateProfileAsync(dto);
            if (ok)
            {
                AppState.SetAgeFromProfile(dto.DateOfBirth);
                var name = string.IsNullOrWhiteSpace(dto.LastName)
                    ? dto.FirstName
                    : $"{dto.FirstName} {dto.LastName}";
                await SecureStorage.SetAsync("user_name", name ?? "");
                await DisplayAlert("Uspješno", "Profil je sačuvan.", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Greška", "Nije moguće sačuvati profil.", "OK");
            }
        }
    }
}
