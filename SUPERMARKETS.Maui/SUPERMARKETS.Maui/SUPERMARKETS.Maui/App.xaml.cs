using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui
{
    public partial class App : Application
    {
        public App(ThemeService themeService, AppShell shell)
        {
            // ── Global exception handleri ─────────────────────────────────────
            // Hvataju sve unhandled exceptione i pišu u lokalni log fajl.
            // Log se uploaduje na server pri sljedećem pokretanju aplikacije.

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                CrashLogger.Save(e.ExceptionObject as Exception);
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                CrashLogger.Save(e.Exception);
                e.SetObserved(); // spriječi da app crasha zbog unobserved task exceptiona
            };

            try
            {
                InitializeComponent();
                themeService.ApplyOnStartup();

                // ── Navigacijski breadcrumbs ──────────────────────────────────
                // Prati kojim stranicama je korisnik prišao, bez modifikacije svake page.
                shell.Navigated += (_, e) =>
                {
                    var route = e.Current?.Location?.OriginalString ?? "unknown";
                    // Ukloni prefiks "//" koji MAUI dodaje shell rutama
                    var clean = route.TrimStart('/');
                    BreadcrumbTracker.Instance.Add($"Nav: {clean}");
                };

                MainPage = shell;
            }
            catch (Exception ex)
            {
                CrashLogger.Save(ex);

                MainPage = new ContentPage
                {
                    Content = new Label
                    {
                        Text = $"GREŠKA pri pokretanju:\n{ex.Message}\n\n{ex.InnerException?.Message}",
                        TextColor = Colors.Red,
                        Margin = new Thickness(20)
                    }
                };
            }
        }
    }
}
