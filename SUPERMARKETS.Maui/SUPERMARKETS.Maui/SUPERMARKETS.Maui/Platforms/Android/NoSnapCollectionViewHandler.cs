using AndroidX.RecyclerView.Widget;
using Microsoft.Maui.Controls.Handlers.Items;

namespace SUPERMARKETS.Maui
{
    public class NoSnapCollectionViewHandler : CollectionViewHandler
    {
        protected override void ConnectHandler(RecyclerView platformView)
        {
            base.ConnectHandler(platformView);

            // Eliminiši "bounce" na krajevima liste
            platformView.OverScrollMode = Android.Views.OverScrollMode.Never;

            // Eliminiši animacije stavki pri dodavanju/mijenjanju (ovo je najčešći uzrok "sjeckanja")
            platformView.SetItemAnimator(null);

            // Eliminiši LayoutAnimation koja se primjenjuje pri prvom punjenju liste
            platformView.LayoutAnimation = null;

            // RecyclerView container neće mijenjati veličinu kad se dodaju stavke —
            // preskočiti re-measure i time ubrzati dodavanje novih stranica
            platformView.HasFixedSize = true;

            // Povećan off-screen cache — drži više invisible viewova u memoriji
            // da se izbjegne ponovna inflate+measure pri brzom scrollu
            platformView.SetItemViewCacheSize(20);

            // Povećan recycle pool — smanjuje kreiranje novih View objekata tokom scrolla
            platformView.GetRecycledViewPool().SetMaxRecycledViews(0, 30);

            // InitialPrefetchItemCount: koliko stavki RecyclerView prefetchuje
            // PRIJE nego što postanu vidljive — kritično za gladak scroll pri brzim pokretima.
            // Mora se pozvati putem Post() jer MAUI postavi LayoutManager NAKON ConnectHandler-a.
            platformView.Post(() =>
            {
                var lm = platformView.GetLayoutManager();
                if (lm is GridLayoutManager glm)
                {
                    // 2-kolumnski grid: prefetchuj 3 reda unaprijed (= 6 stavki)
                    glm.InitialPrefetchItemCount = 6;
                }
                else if (lm is LinearLayoutManager llm)
                {
                    // Lista: prefetchuj 8 stavki unaprijed
                    llm.InitialPrefetchItemCount = 8;
                }
            });
        }
    }
}
