using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using SUPERMARKETS.Maui.Services;
using CommunityToolkit.Maui;
using ZXing.Net.Maui.Controls;
using FFImageLoading.Maui;

namespace SUPERMARKETS.Maui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureMauiHandlers(handlers =>
                {
#if ANDROID
                    handlers.AddHandler<CollectionView, NoSnapCollectionViewHandler>();
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("MaterialSymbolsRounded.ttf", "MaterialSymbols");
                });

#if IOS || MACCATALYST
            builder.Services.AddSingleton<IAppleSignInService, Platforms.iOS.AppleSignInService>();
#else
            builder.Services.AddSingleton<IAppleSignInService, Platforms.Android.AppleSignInService>();
#endif
            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddSingleton<AppShell>();
            builder.Services.AddSingleton<ThemeService>();
            builder.Services.AddSingleton<ShoppingCartService>();
            builder.Services.AddSingleton<FamilyCartService>();
            builder.Services.AddSingleton<ProductPreloadService>();

            builder.Services.AddTransient<Pages.SplashPage>();
            builder.Services.AddTransient<Pages.LoginPage>();
            builder.Services.AddTransient<Pages.ProductsPage>();
            builder.Services.AddTransient<Pages.ShoppingListPage>();
            builder.Services.AddTransient<Pages.OptimizePage>();
            builder.Services.AddTransient<Pages.AddToFridgePage>();
            builder.Services.AddTransient<Pages.ScanReceiptPage>();
            builder.Services.AddTransient<Pages.SettingsPage>();
            builder.Services.AddTransient<Pages.FamilyPage>();        // ← NOVO
            builder.Services.AddTransient<Pages.SharedCartPage>();    // ← NOVO
            builder.Services.AddTransient<Pages.FamilyOptimizePage>();// ← NOVO
            builder.Services.AddTransient<Pages.ChefPage>();
            builder.Services.AddTransient<Pages.AddCustomFridgePage>();
            builder.Services.AddTransient<Pages.SellersPage>();
            builder.Services.AddTransient<Pages.ThemePage>();
            builder.Services.AddTransient<Pages.ProfilePage>();
            builder.Services.AddTransient<Pages.HealthPage>();
            builder.Services.AddTransient<Pages.PointsPage>();
            builder.Services.AddTransient<Pages.RewardsPage>();
            builder.Services.AddTransient<Pages.ReceiptHistoryPage>();
            builder.Services.AddTransient<Pages.SavedRecipesPage>();
            builder.Services.AddTransient<Pages.FavoritesPage>();
            builder.Services.AddTransient<Pages.ProductDetailPage>();
            builder.Services.AddTransient<Pages.RegisterPage>();
            builder.Services.AddTransient<Pages.EmailSentPage>();


            builder.UseFFImageLoading();

            builder.UseMauiApp<App>()
                .UseBarcodeReader()
                .UseMauiCommunityToolkit();

#if DEBUG
            builder.Logging.AddDebug();
#endif

#if ANDROID
            Microsoft.Maui.Handlers.RefreshViewHandler.Mapper
                .AppendToMapping("FixSwipeRefresh", (handler, view) =>
                {
                    if (handler.PlatformView is AndroidX.SwipeRefreshLayout.Widget.SwipeRefreshLayout swipe)
                    {
                        swipe.OverScrollMode = Android.Views.OverScrollMode.Never;
                        // Fix SwipeRefreshLayout gesture interception — without this,
                        // it "fights" the RecyclerView for touch events mid-scroll,
                        // causing the snap/stutter at the start of every scroll gesture.
                        swipe.SetOnChildScrollUpCallback(new SwipeChildScrollCallback());
                    }
                });
#endif

            var app = builder.Build();

            // ── Upload pending crash logova ───────────────────────────────────
            // Ako je prethodna sesija crashala, logovi su sačuvani lokalno.
            // Pokušaj da ih pošalješ na server u background threadu, pa obriši.
            _ = Task.Run(async () =>
            {
                try
                {
                    var pending = CrashLogger.GetPending();
                    if (pending != null)
                    {
                        var api = app.Services.GetRequiredService<ApiService>();
                        var uploaded = await api.UploadCrashLogsAsync(pending);
                        if (uploaded) CrashLogger.Clear();
                    }
                }
                catch { /* upload je best-effort, ignorišemo grešku */ }
            });

            return app;
        }
    }
}