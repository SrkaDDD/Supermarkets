using Android.App;
using Android.Content;
using Android.Content.PM;

namespace SUPERMARKETS.Maui.Platforms.Android
{
    [Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
    [IntentFilter(new[] { Intent.ActionView },
        Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
        DataScheme = "com.cybrdynesystems.napopustu",
        DataHost = "oauth")]
    public class WebAuthenticatorActivity : WebAuthenticatorCallbackActivity
    {
    }
}