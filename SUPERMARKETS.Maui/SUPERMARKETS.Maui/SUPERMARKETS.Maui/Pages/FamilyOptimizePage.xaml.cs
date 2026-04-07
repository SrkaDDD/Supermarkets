using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class FamilyOptimizePage : ContentPage
    {
        private readonly ApiService _api;
        private readonly FamilyCartService _family;
        private FamilyOptimizeResponse? _lastResult;
        private string _mode = "cheapest"; // cheapest | minstores

        public FamilyOptimizePage(ApiService api, FamilyCartService family)
        {
            InitializeComponent();
            _api = api;
            _family = family;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await RunOptimizationAsync();
        }

        private async void OnAssignToggleChanged(object sender, ToggledEventArgs e)
        {
            // Re-run jer API vraća različite rezultate sa/bez memberIds (assignments)
            await RunOptimizationAsync();
        }

        private void OnModeChanged(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            _mode = btn.CommandParameter?.ToString() ?? "cheapest";

            BtnCheapest.BackgroundColor = _mode == "cheapest"
                ? Color.FromArgb("#E63946")
                : GetAppColor("AppBorder");
            BtnCheapest.TextColor = _mode == "cheapest"
                ? Colors.White
                : GetAppColor("AppTextPrimary");

            BtnMinStores.BackgroundColor = _mode == "minstores"
                ? Color.FromArgb("#E63946")
                : GetAppColor("AppBorder");
            BtnMinStores.TextColor = _mode == "minstores"
                ? Colors.White
                : GetAppColor("AppTextPrimary");

            if (_lastResult != null)
                ShowResult(_lastResult);
        }

        private async Task RunOptimizationAsync()
        {
            if (!_family.Items.Any())
            {
                EmptyLabel.Text = "Zajednička korpa je prazna.";
                EmptyLabel.IsVisible = true;
                SavingsBanner.IsVisible = false;
                ModeSelectorPanel.IsVisible = false;
                StoresCollection.ItemsSource = null;
                return;
            }

            Loader.IsVisible = true;
            Loader.IsRunning = true;
            SavingsBanner.IsVisible = false;
            ModeSelectorPanel.IsVisible = false;
            StoresCollection.ItemsSource = null;
            EmptyLabel.IsVisible = false;

            try
            {
                List<string>? memberIds = null;
                if (AssignToggle.IsToggled && _family.CurrentGroup != null)
                {
                    memberIds = _family.CurrentGroup.Members
                        .Select(m => m.UserId)
                        .ToList();
                }

                FamilyOptimizeResponse? result = await _api.OptimizeFamilyCartAsync(memberIds: memberIds);
                _lastResult = result;

                if (result is null)
                {
                    EmptyLabel.Text = "Optimizacija nije uspjela. Pokušaj ponovo.";
                    EmptyLabel.IsVisible = true;
                    return;
                }

                if (result.NoStoresInRadius)
                {
                    EmptyLabel.Text = "Nema prodavnica u zadatom radijusu.";
                    EmptyLabel.IsVisible = true;
                    return;
                }

                if (!result.StoreGroups.Any())
                {
                    EmptyLabel.Text = "Nema rezultata. Provjeri da li su cijene dostupne za proizvode u korpi.";
                    EmptyLabel.IsVisible = true;
                    return;
                }

                ShowResult(result);

                if (result.MissingProducts.Any())
                {
                    await DisplayAlert("Napomena",
                        $"{result.MissingProducts.Count} proizvod(a) nije pronađen u ni jednoj prodavnici.",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                EmptyLabel.Text = $"Greška: {ex.Message}";
                EmptyLabel.IsVisible = true;
            }
            finally
            {
                Loader.IsRunning = false;
                Loader.IsVisible = false;
            }
        }

        private void ShowResult(FamilyOptimizeResponse result)
        {
            ModeSelectorPanel.IsVisible = true;

            // Odaberi koji set prodavnica prikazati ovisno o modu
            // Family optimize API vraća jedan optimizovan set — prikazujemo ga u oba moda
            // Razlika: minstores grupira po manje radnji (API već radi to), cheapest je default
            var storeGroups = result.StoreGroups;

            if (_mode == "minstores")
            {
                // Sortiraj po subtotalu (najveći prvi) da vidimo gdje je najviše stavki
                storeGroups = storeGroups.OrderByDescending(s => s.Items.Count).ToList();
            }
            else
            {
                storeGroups = storeGroups.OrderBy(s => s.SellerName).ToList();
            }

            // Primijeni raspored po osobama ako je toggle uključen
            if (AssignToggle.IsToggled)
            {
                storeGroups = result.StoreGroups
                    .Where(sg => result.StoreGroups.Any(s => s.AssignedMember != null))
                    .ToList();
                if (!storeGroups.Any())
                    storeGroups = result.StoreGroups;
            }

            if (result.SavingsVsSingleStore > 0)
            {
                SavingsBanner.IsVisible = true;
                SavingsLabel.Text = $"− {result.SavingsVsSingleStore:F2} €";
                TotalLabel.Text = $"{result.OptimizedTotal:F2} €";
            }

            var storeVms = storeGroups.Select(sg => new FamilyStoreGroupVm
            {
                SellerName = sg.SellerName,
                Subtotal = sg.Subtotal,
                Address = sg.Address,
                HasAddress = !string.IsNullOrEmpty(sg.Address),
                AssignedDisplay = sg.AssignedMember != null
                    ? $"→ {sg.AssignedMember.DisplayName}"
                    : null,
                HasAssignment = sg.AssignedMember != null,
                Items = sg.Items.Select(i => new FamilyStoreItemVm
                {
                    ProductName = i.ProductName,
                    Price = i.Price,
                    TotalQuantity = i.TotalQuantity
                }).ToList()
            }).ToList();

            StoresCollection.ItemsSource = storeVms;
        }

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }
    }

    // ViewModeli za prikaz rezultata
    public class FamilyStoreGroupVm
    {
        public string SellerName { get; set; } = "";
        public decimal Subtotal { get; set; }
        public string? Address { get; set; }
        public bool HasAddress { get; set; }
        public string? AssignedDisplay { get; set; }
        public bool HasAssignment { get; set; }
        public List<FamilyStoreItemVm> Items { get; set; } = new();
    }

    public class FamilyStoreItemVm
    {
        public string ProductName { get; set; } = "";
        public decimal Price { get; set; }
        public decimal TotalQuantity { get; set; }
    }
}
