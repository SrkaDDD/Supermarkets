using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ThemePage : ContentPage
    {
        private readonly ThemeService _theme;

        public ThemePage(ThemeService theme)
        {
            InitializeComponent();
            _theme = theme;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            UpdateChecks();
        }

        private void UpdateChecks()
        {
            CheckLight.IsVisible = _theme.CurrentTheme == Services.AppTheme.Light;
            CheckDark.IsVisible  = _theme.CurrentTheme == Services.AppTheme.Dark;
            CheckBrand.IsVisible = _theme.CurrentTheme == Services.AppTheme.Brand;
        }

        private void OnLightTheme(object sender, TappedEventArgs e)
        { _theme.SetTheme(Services.AppTheme.Light); UpdateChecks(); }

        private void OnDarkTheme(object sender, TappedEventArgs e)
        { _theme.SetTheme(Services.AppTheme.Dark); UpdateChecks(); }

        private void OnBrandTheme(object sender, TappedEventArgs e)
        { _theme.SetTheme(Services.AppTheme.Brand); UpdateChecks(); }
    }
}
