using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class AddCustomFridgePage : ContentPage
    {
        private readonly ApiService _api;

        // Stanje
        private int? _selectedProductId = null;
        private string _selectedName = "";
        private string _selectedWeightType = "kom";
        private decimal _quantity = 1;
        private bool _isCustom = false;
        private decimal? _productWeight = null; // Težina iz pakovanja (npr. 1000 za 1L mlijeko)

        private CancellationTokenSource? _searchCts;

        // Koraci za fino podešavanje (indeksi: 0=najmanji, 3=najveći)
        private decimal[] _steps = [5m, 10m, 50m, 100m];
        private int _pieces = 1;

        private void UpdateAdjustButtons()
        {
            _steps = _selectedWeightType.ToLower() switch
            {
                "g"  or "ml" => [5m, 10m, 50m, 100m],
                "kg" or "l"  => [0.05m, 0.1m, 0.5m, 1m],
                _            => [1m, 2m, 5m, 10m]
            };

            var u = _selectedWeightType.ToLower() == "kom" ? " kom" : _selectedWeightType;
            MinusBtn1.Text = $"-{_steps[3]}{u}";
            MinusBtn2.Text = $"-{_steps[2]}{u}";
            MinusBtn3.Text = $"-{_steps[1]}{u}";
            MinusBtn4.Text = $"-{_steps[0]}{u}";
            PlusBtn1.Text  = $"+{_steps[0]}{u}";
            PlusBtn2.Text  = $"+{_steps[1]}{u}";
            PlusBtn3.Text  = $"+{_steps[2]}{u}";
            PlusBtn4.Text  = $"+{_steps[3]}{u}";
        }

        private string FormatQty(decimal qty) => _selectedWeightType.ToLower() switch
        {
            "ml" when qty >= 1000 => $"{qty / 1000:0.##} l",
            "g"  when qty >= 1000 => $"{qty / 1000:0.##} kg",
            "ml" => $"{qty:0} ml",
            "g"  => $"{qty:0} g",
            "kg" => $"{qty:0.##} kg",
            "l"  => $"{qty:0.##} l",
            _    => $"{(int)qty} kom"
        };

        private decimal DefaultQty => _selectedWeightType.ToLower() switch
        {
            "g"  => 100m,
            "ml" => 250m,
            "kg" => 0.5m,
            "l"  => 1m,
            _    => 1m
        };

        public AddCustomFridgePage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SearchEntry.Focus();
        }

        // ── Search ────────────────────────────────────────────────────────────

        private async void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            var text = e.NewTextValue?.Trim() ?? "";

            _searchCts?.Cancel();
            _searchCts = new CancellationTokenSource();

            if (text.Length < 2)
            {
                ResultsCollection.IsVisible = false;
                AddCustomOption.IsVisible = false;
                SearchHintLabel.IsVisible = true;
                SearchLoader.IsRunning = false;
                SearchLoader.IsVisible = false;
                return;
            }

            SearchLoader.IsRunning = true;
            SearchLoader.IsVisible = true;
            SearchHintLabel.IsVisible = false;

            try
            {
                await Task.Delay(400, _searchCts.Token);
                var results = await _api.FridgeSearchAsync(text);

                if (_searchCts.Token.IsCancellationRequested) return;

                SearchLoader.IsRunning = false;
                SearchLoader.IsVisible = false;

                if (results != null && results.Count > 0)
                {
                    ResultsCollection.ItemsSource = results;
                    ResultsCollection.IsVisible = true;
                    SearchHintLabel.IsVisible = false;
                }
                else if (results != null)
                {
                    // API odgovorio ali nema rezultata
                    ResultsCollection.IsVisible = false;
                    SearchHintLabel.Text = $"Nema rezultata za \"{text}\"";
                    SearchHintLabel.IsVisible = true;
                }
                else
                {
                    // API nije dostupan ili greška
                    ResultsCollection.IsVisible = false;
                    SearchHintLabel.Text = "Pretraga trenutno nije dostupna. Koristi ručni unos.";
                    SearchHintLabel.IsVisible = true;
                }

                AddCustomLabel.Text = $"Dodaj \"{text}\" ručno";
                AddCustomOption.IsVisible = true;
            }
            catch (TaskCanceledException) { }
            catch
            {
                SearchLoader.IsRunning = false;
                SearchLoader.IsVisible = false;
                SearchHintLabel.Text = "Greška pri pretrazi. Koristi ručni unos.";
                SearchHintLabel.IsVisible = true;
                AddCustomLabel.Text = $"Dodaj \"{text}\" ručno";
                AddCustomOption.IsVisible = true;
            }
        }

        // ── Odabir proizvoda ──────────────────────────────────────────────────

        private void OnProductSelected(object sender, TappedEventArgs e)
        {
            if (e.Parameter is not FridgeSearchItem item) return;

            _selectedProductId = item.Id;
            _selectedName = item.DisplayName;
            _selectedWeightType = item.WeightType ?? "kom";
            _isCustom = item.WeightType == null; // unknown unit → show picker like custom
            _productWeight = (_selectedWeightType == "kom")
                ? (item.NumberInPackaging > 0 ? (decimal?)item.NumberInPackaging : null)
                : (item.Weight > 0 ? item.Weight : null);

            ShowQuantityPanel();
        }

        private void OnAddCustomTapped(object sender, TappedEventArgs e)
        {
            var text = SearchEntry.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(text)) return;

            _selectedProductId = null;
            _selectedName = text;
            _selectedWeightType = "kom";
            _isCustom = true;
            _productWeight = null;

            ShowQuantityPanel();
        }

        private void ShowQuantityPanel()
        {
            _pieces = 1;
            _quantity = _productWeight ?? DefaultQty;

            SelectedNameLabel.Text = _selectedName;
            SelectedUnitLabel.Text = _isCustom && _selectedProductId == null
                ? "Vlastiti unos (nije u bazi)"
                : _isCustom
                    ? "Odaberi jedinicu mjere"
                    : GetUnitDescription();

            // Pokaži sekciju za komade samo kad znamo gramažu pakovanja
            bool showPieces = _productWeight.HasValue && _productWeight > 0;
            PiecesSection.IsVisible = showPieces;
            if (showPieces) UpdatePiecesLabel();

            UpdateAdjustButtons();
            UpdateQtyLabel();

            // Za custom unos - pokaži picker jedinice
            if (_isCustom)
            {
                BuildUnitChips();
                UnitPickerSection.IsVisible = true;
            }
            else
            {
                UnitPickerSection.IsVisible = false;
            }

            SearchPanel.IsVisible = false;
            QuantityPanel.IsVisible = true;
            AddButtonSection.IsVisible = true;
        }

        private void BuildUnitChips()
        {
            UnitChipsLayout.Children.Clear();
            var units = new[] { ("kom", "🔢 Komadi"), ("g", "⚖️ Grami"), ("kg", "⚖️ Kilogrami"), ("ml", "🥛 Mililitri"), ("l", "🥛 Litri") };

            foreach (var (unit, label) in units)
            {
                var isActive = unit == _selectedWeightType;
                var border = new Border
                {
                    BackgroundColor = isActive ? Color.FromArgb("#1AE63946") : (Color)Application.Current!.Resources["AppSurface"],
                    Stroke = isActive ? Color.FromArgb("#E63946") : (Color)Application.Current!.Resources["AppBorder"],
                    StrokeThickness = isActive ? 1.5 : 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                    Padding = new Thickness(12, 7),
                    Content = new Label
                    {
                        Text = label,
                        FontSize = 12,
                        TextColor = isActive ? Color.FromArgb("#E63946") : (Color)Application.Current!.Resources["AppTextHint"],
                        FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None
                    }
                };

                var u = unit;
                border.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() => OnUnitSelected(u))
                });

                UnitChipsLayout.Children.Add(border);
            }
        }

        private void OnUnitSelected(string unit)
        {
            _selectedWeightType = unit;
            _quantity = DefaultQty;
            UpdateAdjustButtons();
            UpdateQtyLabel();
            SelectedUnitLabel.Text = GetUnitDescription();
            BuildUnitChips();
        }

        private string GetUnitDescription() => _selectedWeightType.ToLower() switch
        {
            "g"  => "Mjeri se u gramima",
            "kg" => "Mjeri se u kilogramima",
            "ml" => "Mjeri se u mililitrima",
            "l"  => "Mjeri se u litrima",
            _    => "Mjeri se u komadima"
        };

        // ── Pieces (broj komada pakovanja) ────────────────────────────────────

        private void OnIncreasePieces(object sender, EventArgs e)
        {
            _pieces++;
            _quantity = _pieces * _productWeight!.Value;
            UpdatePiecesLabel();
            UpdateQtyLabel();
        }

        private void OnDecreasePieces(object sender, EventArgs e)
        {
            if (_pieces > 1) _pieces--;
            _quantity = _pieces * _productWeight!.Value;
            UpdatePiecesLabel();
            UpdateQtyLabel();
        }

        private void UpdatePiecesLabel()
        {
            PiecesLabel.Text = $"{_pieces} kom";
            PiecesCalcLabel.Text = $"{_pieces} × {FormatQty(_productWeight!.Value)} = {FormatQty(_quantity)}";
        }

        // ── Fino podešavanje količine ─────────────────────────────────────────

        private void Adjust(decimal delta)
        {
            var newQty = _quantity + delta;
            if (newQty < _steps[0]) newQty = _steps[0];
            _quantity = newQty;
            UpdateQtyLabel();
        }

        private void OnAdjustMinus1(object sender, EventArgs e) => Adjust(-_steps[3]);
        private void OnAdjustMinus2(object sender, EventArgs e) => Adjust(-_steps[2]);
        private void OnAdjustMinus3(object sender, EventArgs e) => Adjust(-_steps[1]);
        private void OnAdjustMinus4(object sender, EventArgs e) => Adjust(-_steps[0]);
        private void OnAdjustPlus1(object sender, EventArgs e)  => Adjust(_steps[0]);
        private void OnAdjustPlus2(object sender, EventArgs e)  => Adjust(_steps[1]);
        private void OnAdjustPlus3(object sender, EventArgs e)  => Adjust(_steps[2]);
        private void OnAdjustPlus4(object sender, EventArgs e)  => Adjust(_steps[3]);

        private async void OnQtyTapped(object sender, TappedEventArgs e)
        {
            var hint = _selectedWeightType.ToLower() switch
            {
                "g"  => "Unesi količinu u gramima (npr. 250)",
                "kg" => "Unesi količinu u kilogramima (npr. 1.5)",
                "ml" => "Unesi količinu u mililitrima (npr. 500)",
                "l"  => "Unesi količinu u litrima (npr. 1.5)",
                _    => "Unesi broj komada"
            };

            var input = await DisplayPromptAsync(
                "Unesi količinu", hint,
                initialValue: _quantity.ToString("G"),
                keyboard: Keyboard.Numeric);

            if (string.IsNullOrWhiteSpace(input)) return;

            if (decimal.TryParse(input.Replace(',', '.'),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var val) && val > 0)
            {
                _quantity = val;
                UpdateQtyLabel();
            }
        }

        private void UpdateQtyLabel() => QtyValueLabel.Text = FormatQty(_quantity);

        // ── Navigacija ────────────────────────────────────────────────────────

        private void OnChangeSelectionClicked(object sender, EventArgs e)
        {
            SearchPanel.IsVisible = true;
            QuantityPanel.IsVisible = false;
            AddButtonSection.IsVisible = false;
            SearchEntry.Focus();
        }

        private async void OnCancelClicked(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("..");

        // ── Dodaj u frižider ──────────────────────────────────────────────────

        private async void OnAddToFridgeClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedName)) return;

            try
            {
                bool success;

                if (_selectedProductId.HasValue)
                {
                    // Poznati proizvod iz baze (sa ili bez odabira jedinice)
                    var wt = _isCustom ? _selectedWeightType : null; // pošalji samo kad korisnik birao
                    await _api.AddFridgeByProductIdAsync(_selectedProductId.Value, _quantity, wt);
                    success = true;
                }
                else
                {
                    // Custom unos (nije u bazi)
                    success = await _api.AddCustomFridgeItemAsync(_selectedName, _quantity, _selectedWeightType);
                }

                if (success)
                    await Shell.Current.GoToAsync("..");
                else
                    await DisplayAlert("Greška", "Nije moguće dodati stavku.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }
    }
}
