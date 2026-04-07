namespace SUPERMARKETS.Maui.Services
{
    public enum AppTheme { Light, Dark, Brand }

    public class ThemeService
    {
        private const string ThemeKey = "app_theme";
        public AppTheme CurrentTheme { get; private set; } = AppTheme.Light;
        public event Action<AppTheme>? ThemeChanged;

        public ThemeService()
        {
            // Učitaj sačuvanu temu
            var saved = Preferences.Get(ThemeKey, "Light");
            CurrentTheme = Enum.TryParse<AppTheme>(saved, out var theme)
                ? theme : AppTheme.Light;
        }

        public void SetTheme(AppTheme theme)
        {
            CurrentTheme = theme;
            Preferences.Set(ThemeKey, theme.ToString());
            ApplyTheme(theme);
            ThemeChanged?.Invoke(theme);
        }

        public void ApplyTheme(AppTheme theme)
        {
            var dict = Application.Current!.Resources;

            switch (theme)
            {
                case AppTheme.Light:
                    dict["AppBackground"] = Color.FromArgb("#F5F5F5");
                    dict["AppSurface"] = Color.FromArgb("#FFFFFF");
                    dict["AppBorder"] = Color.FromArgb("#E0E0E0");
                    dict["AppTextPrimary"] = Color.FromArgb("#1A1A1A");
                    dict["AppTextSecondary"] = Color.FromArgb("#666666");
                    dict["AppTextHint"] = Color.FromArgb("#999999");
                    dict["AppHeader"] = Color.FromArgb("#E63946");
                    Application.Current.UserAppTheme =
                        Microsoft.Maui.ApplicationModel.AppTheme.Light;
                    break;

                case AppTheme.Dark:
                    dict["AppBackground"] = Color.FromArgb("#121212");
                    dict["AppSurface"] = Color.FromArgb("#1E1E1E");
                    dict["AppBorder"] = Color.FromArgb("#333333");
                    dict["AppTextPrimary"] = Color.FromArgb("#F5F5F5");
                    dict["AppTextSecondary"] = Color.FromArgb("#AAAAAA");
                    dict["AppTextHint"] = Color.FromArgb("#666666");
                    dict["AppHeader"] = Color.FromArgb("#1E1E1E");
                    Application.Current.UserAppTheme =
                        Microsoft.Maui.ApplicationModel.AppTheme.Dark;
                    break;

                case AppTheme.Brand:
                    dict["AppBackground"] = Color.FromArgb("#1A0A0B");
                    dict["AppSurface"] = Color.FromArgb("#2D1215");
                    dict["AppBorder"] = Color.FromArgb("#5C1F26");
                    dict["AppTextPrimary"] = Color.FromArgb("#FFFFFF");
                    dict["AppTextSecondary"] = Color.FromArgb("#FFAAAA");
                    dict["AppTextHint"] = Color.FromArgb("#CC7777");
                    dict["AppHeader"] = Color.FromArgb("#2D1215");
                    Application.Current.UserAppTheme =
                        Microsoft.Maui.ApplicationModel.AppTheme.Dark;
                    break;
            }
        }

        public void ApplyOnStartup() => ApplyTheme(CurrentTheme);
    }
}