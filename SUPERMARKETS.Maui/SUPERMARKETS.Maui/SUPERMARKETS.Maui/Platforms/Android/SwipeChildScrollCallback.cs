using AndroidX.SwipeRefreshLayout.Widget;

namespace SUPERMARKETS.Maui
{
    /// <summary>
    /// Tells SwipeRefreshLayout to only intercept touches when RecyclerView
    /// is actually at the top (scrollY=0). Without this, SwipeRefreshLayout
    /// "fights" the RecyclerView for every touch event, causing the snap/jerk
    /// feeling at the start of each scroll gesture.
    /// </summary>
    class SwipeChildScrollCallback : Java.Lang.Object, SwipeRefreshLayout.IOnChildScrollUpCallback
    {
        public bool CanChildScrollUp(SwipeRefreshLayout parent, Android.Views.View? child)
            => child?.CanScrollVertically(-1) ?? false;
    }
}
