using System.ComponentModel;
using System.Text.Json;
using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class AddToFridgePage : ContentPage
    {
        private readonly ApiService _api;
        private readonly List<ReceiptItemDto> _receiptItems;
        private readonly string? _receiptIic;
        private List<FridgeSelectionItem> _selectionItems = new();

        public AddToFridgePage(ApiService api, List<ReceiptItemDto> receiptItems, string? receiptIic)
        {
            InitializeComponent();
            _api = api;
            _receiptItems = receiptItems;
            _receiptIic = receiptIic;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Postavi token ako postoji — ne tjeraj na login ovdje
            var token = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(token))
                _api.SetToken(token);

            await LoadItemsWithAi();
        }

        private async Task LoadItemsWithAi()
        {
            _selectionItems = _receiptItems.Select(i => new FridgeSelectionItem
            {
                NazivStavke = i.Naziv ?? "",
                Quantity = i.Kolicina > 0 ? i.Kolicina : 1,
                IsSelected = true,
                IsEdible = true,
                IsEdibleLabel = "⏳ provjera...",
                IsEdibleColor = Colors.Gray
            }).ToList();

            ItemsCollection.ItemsSource = _selectionItems;
            SubtitleLabel.Text = $"{_selectionItems.Count} stavki sa računa";

            AiLoadingIndicator.IsVisible = true;
            AiLoadingIndicator.IsRunning = true;
            AiBanner.IsVisible = true;
            AiBannerLabel.Text = "🔍 Provjera jestivih stavki...";

            try
            {
                var names = _selectionItems.Select(i => i.NazivStavke).ToList();
                var edibleResults = await _api.CheckEdibleFromDbAsync(names);

                int edibleCount = 0;
                foreach (var item in _selectionItems)
                {
                    var result = edibleResults.FirstOrDefault(r =>
                        r.Naziv.Equals(item.NazivStavke, StringComparison.OrdinalIgnoreCase));

                    if (result != null)
                    {
                        item.IsEdible = result.IsEdible;
                        item.IsSelected = result.IsEdible;
                        item.IsEdibleLabel = result.IsEdible ? "✅ jestivo" : "❌ nejestivo";
                        item.IsEdibleColor = result.IsEdible
                            ? Color.FromArgb("#4CAF50")
                            : Color.FromArgb("#F44336");

                        if (result.IsEdible) edibleCount++;
                    }
                }

                ItemsCollection.ItemsSource = null;
                ItemsCollection.ItemsSource = _selectionItems;

                AiBannerLabel.Text = $"✅ Pronađeno {edibleCount} jestivih stavki";
                SubtitleLabel.Text = $"{edibleCount} od {_selectionItems.Count} označeno za frižider";

                await Task.Delay(1500);
                AiBanner.IsVisible = false;
            }
            catch
            {
                AiBannerLabel.Text = "⚠️ Nije dostupno — ručno odaberi stavke";
                foreach (var item in _selectionItems)
                    item.IsEdibleLabel = "";
            }
            finally
            {
                AiLoadingIndicator.IsVisible = false;
                AiLoadingIndicator.IsRunning = false;
            }
        }

        private void OnItemToggled(object sender, TappedEventArgs e)
        {
            if (e.Parameter is FridgeSelectionItem item)
            {
                item.IsSelected = !item.IsSelected;
                UpdateAddButton();
            }
        }

        private void OnIncreaseQuantity(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeSelectionItem item)
                item.Quantity++;
        }

        private void OnDecreaseQuantity(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FridgeSelectionItem item)
                if (item.Quantity > 1) item.Quantity--;
        }

        private void UpdateAddButton()
        {
            var selected = _selectionItems.Count(i => i.IsSelected);
            AddButton.Text = $"🧊 Dodaj {selected} u frižider";
        }

        private async void OnAddToFridgeClicked(object sender, EventArgs e)
        {
            var selected = _selectionItems.Where(i => i.IsSelected).ToList();
            if (!selected.Any())
            {
                await DisplayAlert("Ništa nije odabrano",
                    "Odaberi bar jednu stavku za dodavanje.", "OK");
                return;
            }

            // Provjeri token tek ovdje — pri kliku na dugme
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                bool wantsLogin = await DisplayAlert(
                    "Potreban nalog 👤",
                    "Za dodavanje u frižider potrebno je da se prijaviš.",
                    "Prijavi se",
                    "Odustani");

                if (!wantsLogin) return;

                // Sačuvaj u fajl — preživi Android OAuth redirect
                var fridgeItems = _receiptItems.Select(r => new FridgeItem
                {
                    ProductName = r.Naziv,
                    Quantity = r.Kolicina
                }).ToList();

                await AppState.SavePendingFridge(_receiptItems, _receiptIic ?? "");

                await Navigation.PopAsync();
                await Shell.Current.GoToAsync("//login");
                return;
            }

            _api.SetToken(token);

            try
            {
                AddButton.IsEnabled = false;
                AddButton.Text = "⏳ Dodajem...";

                await _api.AddToFridgeAsync(new AddToFridgeRequest
                {
                    ReceiptIic = _receiptIic,
                    Items = selected.Select(i => new FridgeItemInput
                    {
                        NazivStavke = i.NazivStavke,
                        Quantity = i.Quantity
                    }).ToList()
                });

                await DisplayAlert("Dodato u frižider! 🧊",
                    $"{selected.Count} stavki je dodano u tvoj frižider.",
                    "OK");

                await Shell.Current.GoToAsync("//fridge");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
                AddButton.IsEnabled = true;
                UpdateAddButton();
            }
        }

        private async void OnSkipClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }

    public class FridgeSelectionItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string NazivStavke { get; set; } = "";

        private decimal _quantity = 1;
        public decimal Quantity
        {
            get => _quantity;
            set { _quantity = value; Notify(); }
        }

        private bool _isSelected = true;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; Notify(); Notify(nameof(CheckboxColor)); }
        }

        public bool IsEdible { get; set; } = true;
        public string IsEdibleLabel { get; set; } = "";

        private Color _isEdibleColor = Colors.Gray;
        public Color IsEdibleColor
        {
            get => _isEdibleColor;
            set { _isEdibleColor = value; Notify(); }
        }

        public Color CheckboxColor => IsSelected
            ? Color.FromArgb("#E63946")
            : Colors.Transparent;

        private void Notify([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
