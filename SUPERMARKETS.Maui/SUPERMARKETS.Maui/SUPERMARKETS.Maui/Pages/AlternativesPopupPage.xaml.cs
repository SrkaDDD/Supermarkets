using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class AlternativesPopupPage : ContentPage
    {
        public AlternativeProduct? SelectedAlternative { get; private set; }
        private readonly TaskCompletionSource<AlternativeProduct?> _tcs = new();

        public Task<AlternativeProduct?> Result => _tcs.Task;

        public AlternativesPopupPage(
            string originalName,
            decimal? originalPrice,
            decimal? originalPricePer1000,
            List<AlternativeProduct> alternatives)
        {
            InitializeComponent();
            TitleLabel.Text = $"Zamjena za: {originalName}";
            SubtitleLabel.Text = $"Trenutna cijena: {originalPrice:F2} € • {alternatives.Count} alternativa";
            AltsCollection.ItemsSource = alternatives
                .OrderBy(a => a.PricePer1000 ?? a.Price)
                .Select(a => new AltViewModel(a, originalPrice, originalPricePer1000))
                .ToList();
        }

        private async void OnAlternativeTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not AltViewModel vm) return;

            bool confirm = await DisplayAlert(
                "Potvrdi zamjenu",
                $"Zamijeniti sa:\n\"{vm.Name}\"\n{vm.PriceText} {vm.SavingsText}?",
                "Da, zamijeni", "Odustani");

            if (!confirm) return;

            _tcs.TrySetResult(vm.Source);
            await Navigation.PopModalAsync();
        }

        private async void OnBackdropTapped(object sender, TappedEventArgs e)
        {
            _tcs.TrySetResult(null);
            await Navigation.PopModalAsync();
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            _tcs.TrySetResult(null);
            await Navigation.PopModalAsync();
        }
    }

    public class AltViewModel  // ← mora biti UNUTAR namespace bloka, ali IZVAN klase
    {
        public AlternativeProduct Source { get; }
        public string Name => Source.Name ?? "";
        public string? PhotoUrl => Source.Photo != null
            ? $"https://api.napopustu.me/api/product/{Source.ProductId}/photo"
            : null;
        public string PriceText => $"{Source.Price:F2} €";
        public string PricePer1000Text => Source.PricePer1000.HasValue
            ? $"{Source.PricePer1000:F2} €/{Source.PackageUnit ?? "kg"}kg"
            : "";
        public bool HasPricePer1000 => Source.PricePer1000.HasValue;
        public string SimilarityText => $"Sličnost: {Source.SimilarityOcjena:F0}%";
        public string SavingsText { get; }

        public AltViewModel(AlternativeProduct source, decimal? originalPrice, decimal? originalPricePer1000)
        {
            Source = source;
            // Compare savings by per-unit price when available, otherwise absolute
            var origRef = originalPricePer1000 ?? originalPrice ?? 0;
            var altRef = source.PricePer1000 ?? source.Price ?? 0;
            var savings = origRef - altRef;
            SavingsText = savings > 0 ? $"uštedi {savings:F2} €/{(source.PricePer1000.HasValue ? (source.PackageUnit ?? "kg") + "kg" : "kom")}" : "";
        }
    }
}