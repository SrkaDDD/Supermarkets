using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;
using Android.Graphics;
using AndroidX.Core.View;

namespace SUPERMARKETS.Maui
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ScreenOrientation = ScreenOrientation.Portrait, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Statusna traka — crvena pozadina, bijele ikone
            if (Window != null)
            {
                Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#E63946"));
                WindowCompat.GetInsetsController(Window, Window.DecorView)
                    .AppearanceLightStatusBars = false; // bijele ikone

                // Navigacijska traka
                Window.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#E63946"));
            }
        }

        protected override void OnResume()
        {
            base.OnResume();

            Android.Util.Log.Debug("FRIDGE_DEBUG", $"OnResume pozvan, HasPendingFridge: {AppState.HasPendingFridge}");

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(500);
                Android.Util.Log.Debug("FRIDGE_DEBUG", $"Nakon delay, HasPendingFridge: {AppState.HasPendingFridge}");
            });
        }
    }


}
