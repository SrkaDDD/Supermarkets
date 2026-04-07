using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class HealthPage : ContentPage
    {
        private readonly ApiService _api;

        public HealthPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadHealth();
        }

        private async Task LoadHealth()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            FormSection.IsVisible = false;

            var h = await _api.GetHealthAsync() ?? new UserHealthDto();

            DiabetesSwitch.IsToggled   = h.HasDiabetes;
            VeganSwitch.IsToggled      = h.IsVegan;
            VegetarianSwitch.IsToggled = h.IsVegetarian && !h.IsVegan;
            LactoseSwitch.IsToggled    = h.IsLactoseIntolerant;
            GlutenSwitch.IsToggled     = h.IsGlutenIntolerant;
            AllergiesEntry.Text        = h.Allergies ?? "";
            NotesEditor.Text           = h.DietaryNotes ?? "";

            // Hook up mutual exclusion after loading (not before, to avoid loops)
            VeganSwitch.Toggled      += OnVeganToggled;
            VegetarianSwitch.Toggled += OnVegetarianToggled;

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
            FormSection.IsVisible = true;
        }

        private void OnVeganToggled(object? sender, ToggledEventArgs e)
        {
            if (e.Value)
                VegetarianSwitch.IsToggled = false;
        }

        private void OnVegetarianToggled(object? sender, ToggledEventArgs e)
        {
            if (e.Value)
                VeganSwitch.IsToggled = false;
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            var dto = new UserHealthDto
            {
                HasDiabetes         = DiabetesSwitch.IsToggled,
                IsVegetarian        = VegetarianSwitch.IsToggled,
                IsVegan             = VeganSwitch.IsToggled,
                IsLactoseIntolerant = LactoseSwitch.IsToggled,
                IsGlutenIntolerant  = GlutenSwitch.IsToggled,
                Allergies           = AllergiesEntry.Text?.Trim(),
                DietaryNotes        = NotesEditor.Text?.Trim()
            };

            var ok = await _api.UpdateHealthAsync(dto);
            if (ok)
            {
                await DisplayAlert("Uspješno", "Zdravstveni profil je sačuvan.", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Greška", "Nije moguće sačuvati podatke.", "OK");
            }
        }
    }
}
