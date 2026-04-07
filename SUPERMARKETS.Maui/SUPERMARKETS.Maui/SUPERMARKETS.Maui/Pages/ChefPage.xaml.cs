using System.Text.Json;
using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ChefPage : ContentPage
    {
        private readonly ApiService _api;

        // Troškovi u poenima
        private const int COST_LUNCH_DINNER = 3;
        private const int COST_BREAKFAST    = 2;
        private const int COST_ADDON        = 1;

        // Wizard state
        private UserHealthDto?  _health;
        private bool            _applyHealth;
        private string?         _selectedMealType;  // "breakfast","lunch","dinner"
        private HashSet<string> _selectedAddons = new(); // "soup","salad","bread","dessert","starter","snack"
        private string?         _selectedCuisine;
        private string?         _selectedDietary;
        private int             _selectedServings = 2;
        private int             _pointsBalance    = 0;
        private int             _rerollCount      = 0;  // broj re-rollova za tekuću sesiju
        private List<FridgeItem> _fridgeItems = new();
        private Dictionary<string, CuisineAvailItem> _cuisineAvail = new();

        // Pantry state
        private List<PantryItemDto> _pantryItems = new();
        private HashSet<string>     _pantryChecked = new();
        private bool                _pantryIsFirstTime = false;
        private bool                _pantryWizardContinue = false; // čeka na sačuvaj da nastavi wizard

        // Za deaktivaciju chip grupe nakon odabira
        private View? _activeChipGroup;

        // Scroll debounce
        private bool _scrollPending = false;

        // Wizard checkpoints — broj djece u chatu prije svakog koraka
        private int _countBeforeHealth;
        private int _countBeforeMealType;
        private int _countBeforeAddons;
        private int _countBeforeCuisine;
        private int _countBeforeDietary;
        private int _countBeforeServings;

        public ChefPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            // Reset svaki put kad se otvori stranica
            _selectedMealType = null;
            _selectedAddons   = new();
            _selectedCuisine  = null;
            _selectedDietary  = null;
            _selectedServings = 2;
            _applyHealth      = false;
            _activeChipGroup  = null;
            _rerollCount      = 0;
            ChatContainer.Children.Clear();
            LoadingOverlay.IsVisible = true;

            await InitAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
        }

        // ── Init ────────────────────────────────────────────────────────────────

        private async Task InitAsync()
        {
            var status = await _api.GetRecipeStatusAsync();
            if (status == null)
            {
                LoadingOverlay.IsVisible = false;
                AddAiMessage("😕 Nije moguće učitati status. Provjeri konekciju i pokušaj ponovo.");
                return;
            }

            _pointsBalance = status.PointsBalance;
            UpdatePointsBadge(_pointsBalance);

            // Paralelno učitaj frižider, zdravlje, dostupnost kuhinja i pantry
            var fridgeTask  = _api.GetFridgeAsync();
            var healthTask  = _api.GetHealthAsync();
            var availTask   = _api.GetCuisineAvailabilityAsync();
            var pantryTask  = _api.GetPantryAsync();
            await Task.WhenAll(fridgeTask, healthTask, availTask, pantryTask);

            _fridgeItems = fridgeTask.Result ?? new();
            _health      = healthTask.Result;
            FridgeLabel.Text = $"🧊 {_fridgeItems.Count} namirnica";

            var avail = availTask.Result;
            _cuisineAvail = avail?.Cuisines
                .ToDictionary(c => c.CuisineKey, c => c)
                ?? new();

            // Pantry
            var pantryResp = pantryTask.Result;
            if (pantryResp != null)
            {
                _pantryItems      = pantryResp.Items;
                _pantryIsFirstTime = pantryResp.IsFirstTime;
                _pantryChecked    = pantryResp.Items
                    .Where(i => i.IsChecked)
                    .Select(i => i.Key)
                    .ToHashSet();
            }

            LoadingOverlay.IsVisible = false;

            // Ako je prvi put — prikaži pantry setup OBAVEZNO prije wizarda
            if (_pantryIsFirstTime)
            {
                _pantryWizardContinue = true;
                ShowPantryOverlay();
                return; // wizard kreće tek nakon sačuvaj
            }

            if (_fridgeItems.Count == 0)
            {
                AddAiMessage("🧊 Frižider ti je prazan!\n\nDodaj namirnice skeniranjem računa ili ručno u sekciji Frižider, pa se vrati ovdje.");
                return;
            }

            await StartWizard();
        }

        // ── Pantry overlay ───────────────────────────────────────────────────────

        private void ShowPantryOverlay()
        {
            PantryItemsContainer.Children.Clear();

            if (_pantryIsFirstTime)
            {
                PantryTitle.Text    = "🧂 Šta imaš u ostavi?";
                PantrySaveBtn.Text  = "Nastavi →";
                // Default checkuj najosnovnije stavke
                if (!_pantryChecked.Any())
                    _pantryChecked = new HashSet<string> { "voda", "so", "ulje", "biber" };
            }
            else
            {
                PantryTitle.Text    = "🧂 Moja ostava";
                PantrySaveBtn.Text  = "Sačuvaj";
            }

            foreach (var item in _pantryItems)
            {
                var isChecked = _pantryChecked.Contains(item.Key);

                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto },
                    },
                    RowDefinitions = new RowDefinitionCollection
                    {
                        new RowDefinition { Height = GridLength.Auto },
                    },
                    Padding = new Thickness(12, 8),
                    BackgroundColor = isChecked
                        ? Color.FromArgb("#1AE63946")
                        : Colors.Transparent,
                };

                var lbl = new Label
                {
                    Text              = item.Label,
                    FontSize          = 14,
                    VerticalOptions   = LayoutOptions.Center,
                    TextColor         = (Color)(Application.Current!.Resources["AppTextPrimary"]),
                };

                var checkIcon = new Label
                {
                    Text            = isChecked ? "✅" : "⬜",
                    FontSize        = 18,
                    VerticalOptions = LayoutOptions.Center,
                };

                row.Add(lbl, 0, 0);
                row.Add(checkIcon, 1, 0);

                // Tap toggles check
                var itemKey = item.Key;
                row.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() =>
                    {
                        if (_pantryChecked.Contains(itemKey))
                            _pantryChecked.Remove(itemKey);
                        else
                            _pantryChecked.Add(itemKey);

                        var nowChecked = _pantryChecked.Contains(itemKey);
                        checkIcon.Text           = nowChecked ? "✅" : "⬜";
                        row.BackgroundColor      = nowChecked
                            ? Color.FromArgb("#1AE63946")
                            : Colors.Transparent;
                    })
                });

                PantryItemsContainer.Children.Add(row);
            }

            PantryOverlay.IsVisible = true;
        }

        private async void OnMyRecipesTapped(object? sender, TappedEventArgs e)
        {
            await Navigation.PushAsync(new SavedRecipesPage(_api));
        }

        private void OnPantryTapped(object? sender, TappedEventArgs e)
        {
            _pantryWizardContinue = false;
            ShowPantryOverlay();
        }

        private void OnPantryBackdropTapped(object? sender, TappedEventArgs e)
        {
            // Klik na backdrop — zatvori samo ako nije first time (wizard mora sačekati)
            if (!_pantryWizardContinue)
                PantryOverlay.IsVisible = false;
        }

        private void OnPantryCloseTapped(object? sender, TappedEventArgs e)
        {
            if (!_pantryWizardContinue)
                PantryOverlay.IsVisible = false;
        }

        private async void OnPantrySaveClicked(object? sender, EventArgs e)
        {
            PantrySaveBtn.IsEnabled = false;
            var saved = await _api.SavePantryAsync(_pantryChecked.ToList());
            PantryOverlay.IsVisible = false;
            PantrySaveBtn.IsEnabled = true;
            _pantryIsFirstTime = false;

            if (_pantryWizardContinue)
            {
                _pantryWizardContinue = false;
                // Sada pokreni wizard
                if (_fridgeItems.Count == 0)
                {
                    AddAiMessage("🧊 Frižider ti je prazan!\n\nDodaj namirnice skeniranjem računa ili ručno u sekciji Frižider, pa se vrati ovdje.");
                    return;
                }
                await StartWizard();
            }
        }

        private void UpdatePointsBadge(int points)
        {
            UsageLabel.Text = $"🪙 {points}";
            var green = Color.FromArgb("#4CAF50");
            var red   = Color.FromArgb("#E63946");
            var isLow = points < COST_LUNCH_DINNER;
            UsageBadge.BackgroundColor = isLow ? Color.FromArgb("#1AE63946") : Color.FromArgb("#1A4CAF50");
            UsageBadge.Stroke          = isLow ? red : green;
            UsageLabel.TextColor       = isLow ? red : green;
        }

        private int CalculateCost()
        {
            var main = _selectedMealType switch
            {
                "breakfast"                          => COST_BREAKFAST,
                "lunch" or "dinner"                  => COST_LUNCH_DINNER,
                _                                    => COST_ADDON   // soup/salad/dessert/starter/bread/snack = 1
            };
            return _rerollCount switch
            {
                0 => main,
                1 => Math.Min(main, 2),
                _ => 1   // nikad ispod 1 poena
            };
        }

        // ── Wizard koraci ────────────────────────────────────────────────────────

        private async Task StartWizard()
        {
            AddAiMessage($"👨‍🍳 Zdravo! Vidim da imaš **{_fridgeItems.Count} namirnica** u frižideru.\n\n🪙 Tvoje stanje: **{_pointsBalance} poena**\n_(Poene zaradiš uploadom računa)_\n\nOdgovori na par pitanja i ja ću predložiti jela koja će te oduševiti. 🎉");
            await Task.Delay(400);
            await ShowMealTypeStep();
        }

        private async Task ShowHealthStep()
        {
            var list = BuildRestrictionsList(_health!);
            AddAiMessage($"👤 Primjećujem da imaš podešeno u zdravstvenom profilu:\n{list}\n\nŽeliš li da ti prilagodim recepte prema svom profilu?");
            await Task.Delay(300);

            AddChoiceButtons(new (string, Func<Task>)[]
            {
                ("✅ Da, prilagodi recepte", async () =>
                {
                    _applyHealth = true;
                    AddUserChoice("Da, prilagodi recepte");
                    await ShowDietaryStep();
                }),
                ("➡️ Ne, regularni recepti", async () =>
                {
                    _applyHealth = false;
                    AddUserChoice("Ne, regularni recepti");
                    await ShowDietaryStep();
                })
            });
        }

        private async Task ShowMealTypeStep()
        {
            _countBeforeMealType = ChatContainer.Children.Count;
            AddAiMessage("🍽️ Šta bi danas da skuvaš?");
            await Task.Delay(200);

            AddChipGrid(new[]
            {
                ("🌅 Doručak",  "breakfast"),
                ("☀️ Ručak",    "lunch"),
                ("🌙 Večera",   "dinner"),
                ("🍲 Supa",     "soup"),
                ("🥗 Salata",   "salad"),
                ("🍰 Desert",   "dessert"),
                ("🫕 Predjelo", "starter"),
                ("🍞 Hljeb",    "bread"),
                ("🍿 Snack",    "snack"),
            }, async (key, label) =>
            {
                _selectedMealType = key;
                AddUserChoice(label);
                await ShowServingsStep();
            });
        }

        private async Task ShowAddOnsStep()
        {
            _countBeforeAddons = ChatContainer.Children.Count;
            _selectedAddons.Clear();

            var isBreakfast = _selectedMealType == "breakfast";
            var addons = isBreakfast
                ? new[] { ("🍎 Snack", "snack"), ("🍞 Hljeb", "bread") }
                : new[] { ("🍲 Supa", "soup"), ("🥗 Salata", "salad"),
                          ("🫕 Predjelo", "starter"), ("🍞 Hljeb", "bread"), ("🍰 Desert", "dessert") };

            AddAiMessage($"✨ Odlično! Možeš dodati i:\n_(svaki dodatak = {COST_ADDON} poen, višestruki odabir)_");
            await Task.Delay(150);

            // Multi-select container
            var addonContainer = new VerticalStackLayout { Spacing = 6 };
            var selectedViews  = new Dictionary<string, Border>();

            var chipWrap = new FlexLayout
            {
                Wrap            = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                Direction       = Microsoft.Maui.Layouts.FlexDirection.Row,
                JustifyContent  = Microsoft.Maui.Layouts.FlexJustify.Start,
                AlignItems      = Microsoft.Maui.Layouts.FlexAlignItems.Start,
            };
            chipWrap.SetValue(FlexLayout.WrapProperty, Microsoft.Maui.Layouts.FlexWrap.Wrap);

            foreach (var (label, key) in addons)
            {
                var chip = new Border
                {
                    BackgroundColor = GetColor("AppBackground"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                    Stroke          = GetColor("AppBorder"),
                    StrokeThickness = 1.5,
                    Padding         = new Thickness(14, 8),
                    Margin          = new Thickness(0, 0, 6, 6),
                    Content         = new Label
                    {
                        Text      = label,
                        FontSize  = 13,
                        TextColor = GetColor("AppTextSecondary")
                    }
                };
                selectedViews[key] = chip;

                var k = key; var l = label;
                chip.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() =>
                    {
                        if (_selectedAddons.Contains(k))
                        {
                            _selectedAddons.Remove(k);
                            chip.BackgroundColor = GetColor("AppBackground");
                            chip.Stroke          = GetColor("AppBorder");
                            ((Label)chip.Content!).TextColor = GetColor("AppTextSecondary");
                        }
                        else
                        {
                            _selectedAddons.Add(k);
                            chip.BackgroundColor = Color.FromArgb("#1AE63946");
                            chip.Stroke          = Color.FromArgb("#E63946");
                            ((Label)chip.Content!).TextColor = Color.FromArgb("#E63946");
                        }
                    })
                });
                chipWrap.Children.Add(chip);
            }

            addonContainer.Children.Add(chipWrap);

            // Nastavi dugme
            var continueBtn = new Button
            {
                Text            = "Nastavi →",
                BackgroundColor = Color.FromArgb("#E63946"),
                TextColor       = Colors.White,
                CornerRadius    = 10,
                HeightRequest   = 44,
                FontSize        = 14,
                FontAttributes  = FontAttributes.Bold
            };
            continueBtn.Clicked += async (_, _) =>
            {
                continueBtn.IsEnabled = false;
                chipWrap.IsEnabled    = false;
                await ShowCostConfirmStep();
            };
            addonContainer.Children.Add(continueBtn);

            ChatContainer.Children.Add(addonContainer);
            ScheduleScroll();
        }

        private async Task ShowCostConfirmStep()
        {
            var cost = CalculateCost();
            if (cost == 0)
            {
                // Besplatno (3. re-roll+) — idi direktno
                await ShowCuisineStep();
                return;
            }

            var mainLabel = _selectedMealType switch
            {
                "breakfast" => "Doručak",
                "lunch"     => "Ručak",
                "dinner"    => "Večera",
                "soup"      => "Supa",
                "salad"     => "Salata",
                "dessert"   => "Desert",
                "starter"   => "Predjelo",
                "bread"     => "Hljeb",
                "snack"     => "Snack",
                _           => "Obrok"
            };
            var mainCostLabel = _rerollCount switch
            {
                0 => $"{(_selectedMealType == "breakfast" ? COST_BREAKFAST : COST_LUNCH_DINNER)} poena",
                1 => "2 poena",
                2 => "1 poen",
                _ => "besplatno"
            };

            if (_pointsBalance < cost)
            {
                AddAiMessage($"😕 Nemaš dovoljno poena.\n\n💰 {mainLabel} košta **{mainCostLabel}**, a imaš **{_pointsBalance} poena**.\n\n_Uploaduj račun da zaradiš poene! 📄_");
                return;
            }

            AddAiMessage($"💰 {mainLabel} košta **{mainCostLabel}**.\nTvoje stanje: {_pointsBalance} poena.");
            await Task.Delay(150);

            AddChoiceButtons(new (string, Func<Task>)[]
            {
                ($"✅ Da, nastavi ({cost} poena)", async () =>
                {
                    AddUserChoice("Nastavi");
                    await ShowCuisineStep();
                }),
                ("✕ Odustani", async () =>
                {
                    AddUserChoice("Odustani");
                    TrimChildrenTo(_countBeforeMealType);
                    _selectedMealType = null;
                    await ShowMealTypeStep();
                })
            });
        }

        private async Task ShowCuisineStep()
        {
            _countBeforeCuisine = ChatContainer.Children.Count;
            AddAiMessage("🌍 Koji stil kuhinje te privlači?\n\n🟢 možeš odmah  🟡 fali 1-2  ○ fali dosta");
            await Task.Delay(200);

            // Reload availability filtered by the already-selected meal type and dietary
            var freshAvail = await _api.GetCuisineAvailabilityAsync(_selectedMealType, _selectedDietary);
            if (freshAvail != null)
                _cuisineAvail = freshAvail.Cuisines.ToDictionary(c => c.CuisineKey, c => c);

            var cuisineOptions = new[]
            {
                ("🏔️ Crnogorska",     "montenegrin"),
                ("🫕 Balkanska",      "balkan"),
                ("🍝 Italijanska",     "italian"),
                ("🫒 Grčka",          "greek"),
                ("🥐 Francuska",      "french"),
                ("🍣 Japanska",       "japanese"),
                ("🥢 Kineska",        "chinese"),
                ("🍛 Indijska",       "indian"),
                ("🌶️ Tajlandska",     "thai"),
                ("🌮 Meksička",       "mexican"),
                ("🥩 Argentinska",    "argentinian"),
                ("🌍 Internacionalna","international"),
                ("💃 Španska",        "spain"),
                ("🌙 Turska",         "turkish"),
                ("🍔 Američka",       "american"),
                ("🕌 Arapska",        "arabian"),
                ("🍺 Njemačka",       "german"),
                ("🎲 Iznenadi me",    null),
            };

            AddCuisineChipGrid(cuisineOptions, async (key, label) =>
            {
                _selectedCuisine = key;
                AddUserChoice(label);
                await GenerateSuggestions();
            });

            AddBackButton("← Promijeni tip obroka", async () =>
            {
                TrimChildrenTo(_countBeforeMealType);
                _selectedMealType = null;
                await ShowMealTypeStep();
            });
        }

        private async Task ShowDietaryStep()
        {
            _countBeforeDietary = ChatContainer.Children.Count;
            AddAiMessage("🥗 Poseban režim ishrane?");
            await Task.Delay(200);

            AddChipGrid(new[]
            {
                ("🚫 Bez dijete",          null),
                ("🥑 Keto",               "keto"),
                ("🥗 Niskokalorično",     "low_calorie"),
                ("⚡ Energetsko",          "high_calorie"),
                ("🌿 Vegetarijansko",     "vegetarian"),
                ("🌱 Vegansko",           "vegan"),
            }, async (key, label) =>
            {
                _selectedDietary = key;
                AddUserChoice(label);
                await ShowCostConfirmStep();
            });

            AddBackButton("← Promijeni broj osoba", async () =>
            {
                TrimChildrenTo(_countBeforeServings);
                _selectedServings = 2;
                _applyHealth = false;
                await ShowServingsStep();
            });
        }

        private async Task ShowServingsStep()
        {
            _countBeforeServings = ChatContainer.Children.Count;
            AddAiMessage("👥 Za koliko osoba pripremaš obrok?");
            await Task.Delay(200);

            AddChipGrid(new[]
            {
                ("1 osoba",  "1"),
                ("2 osobe",  "2"),
                ("3 osobe",  "3"),
                ("4 osobe",  "4"),
                ("5 osoba",  "5"),
                ("6 osoba",  "6"),
                ("8 osoba",  "8"),
                ("10 osoba", "10"),
            }, async (key, label) =>
            {
                _selectedServings = int.TryParse(key, out var n) ? n : 2;
                AddUserChoice(label);

                if (_health != null && HasRestrictions(_health))
                {
                    _countBeforeHealth = ChatContainer.Children.Count;
                    await ShowHealthStep();
                }
                else
                {
                    await ShowDietaryStep();
                }
            });

            AddBackButton("← Promijeni tip jela", async () =>
            {
                TrimChildrenTo(_countBeforeMealType);
                _selectedMealType = null;
                await ShowMealTypeStep();
            });
        }

        // ── Generisanje prijedloga (Haiku) ──────────────────────────────────────

        private async Task GenerateSuggestions()
        {
            AddAiMessage("🧑‍🍳 Gledam šta imaš u frižideru i smišljam nešto posebno za tebe...");
            var indicator = AddTypingIndicator();

            var health = _applyHealth ? _health : null;
            var result = await _api.SuggestMealsAsync(
                _selectedMealType, _selectedCuisine, _selectedDietary, health);

            ChatContainer.Children.Remove(indicator);

            if (result == null || result.Suggestions.Count == 0)
            {
                AddAiMessage("😕 Nisam uspio da generišem prijedloge. Pokušaj ponovo.");
                return;
            }

            AddAiMessage($"✨ Evo **{result.Suggestions.Count} jela** koja mogu da ti napravim!\n\n✅ Odmah  🟡 Može uz zamjenu  ⚠️ Treba kupiti");
            await Task.Delay(250);
            AddSuggestionCards(result.Suggestions);
        }

        private void AddSuggestionCards(List<MealSuggestion> suggestions)
        {
            var container = new VerticalStackLayout { Spacing = 8 };

            foreach (var s in suggestions)
            {
                // Trostepena logika: ✅ odmah / 🟡 zamjena / ⚠️ treba kupiti
                bool isSubstitute = !s.Available && s.Missing.Count == 0 && s.Substitutes.Count > 0;
                bool isMissing    = s.Missing.Count > 0;

                var strokeColor = s.Available  ? Color.FromArgb("#4CAF50")
                                : isSubstitute ? Color.FromArgb("#FFC107")
                                               : Color.FromArgb("#FF9800");

                var card = new Border
                {
                    BackgroundColor = GetColor("AppSurface"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Stroke          = strokeColor,
                    StrokeThickness = 1.5,
                    Padding         = new Thickness(14, 12)
                };

                var inner = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = new GridLength(28) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    ColumnSpacing = 8
                };

                var badge = new Label
                {
                    Text            = s.Available ? "✅" : isSubstitute ? "🟡" : "⚠️",
                    FontSize        = 18,
                    VerticalOptions = LayoutOptions.Center
                };

                var info = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                info.Add(new Label
                {
                    Text           = s.Name,
                    FontSize       = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor      = GetColor("AppTextPrimary"),
                    LineBreakMode  = LineBreakMode.WordWrap
                });

                if (isSubstitute)
                    info.Add(new Label
                    {
                        Text      = $"Može uz zamjenu: {string.Join(", ", s.Substitutes)}",
                        FontSize  = 11,
                        TextColor = Color.FromArgb("#FFC107")
                    });
                else if (isMissing)
                    info.Add(new Label
                    {
                        Text      = $"Treba još: {string.Join(", ", s.Missing)}",
                        FontSize  = 11,
                        TextColor = Color.FromArgb("#FF9800")
                    });

                var arrow = new Label
                {
                    Text            = "›",
                    FontSize        = 22,
                    TextColor       = strokeColor,
                    VerticalOptions = LayoutOptions.Center
                };

                Grid.SetColumn(info,  1);
                Grid.SetColumn(arrow, 2);
                inner.Children.Add(badge);
                inner.Children.Add(info);
                inner.Children.Add(arrow);
                card.Content = inner;

                var tap  = new TapGestureRecognizer();
                var item = s;
                tap.Tapped += async (_, _) =>
                {
                    // Deaktiviraj sve kartice
                    foreach (var child in container.Children)
                        if (child is Border b) b.Opacity = b == card ? 1.0 : 0.4;
                    await OnSuggestionSelected(item);
                };
                card.GestureRecognizers.Add(tap);
                container.Children.Add(card);
            }

            ChatContainer.Children.Add(container);
            ScheduleScroll();
        }

        // ── Recept iz DB-a ───────────────────────────────────────────────────────

        private async Task OnSuggestionSelected(MealSuggestion suggestion)
        {
            AddUserChoice(suggestion.Name);

            // Skidamo poene PRIJE prikazivanja recepta
            var cost = CalculateCost();
            if (cost > 0)
            {
                var deduct = await _api.DeductPointsAsync(cost, "chef_recipe_view");
                if (!deduct.Success)
                {
                    AddAiMessage($"😕 {deduct.Message}");
                    return;
                }
                _pointsBalance = deduct.NewTotal;
                UpdatePointsBadge(_pointsBalance);
            }
            _rerollCount++;

            AddAiMessage($"👨‍🍳 Učitavam recept za **{suggestion.Name}**...");
            var indicator = AddTypingIndicator();

            var meal = await _api.GetMealAsync(suggestion.MealId);
            ChatContainer.Children.Remove(indicator);

            if (meal == null)
            {
                AddAiMessage("😕 Nisam uspio da učitam recept. Pokušaj ponovo.");
                return;
            }

            // Prikaži info header
            var headerParts = new List<string>();
            if (meal.PrepTimeMinutes > 0) headerParts.Add($"⏱ {meal.PrepTimeMinutes} min");
            if (meal.IsFasting) headerParts.Add("🌿 Posno");
            headerParts.Add($"🍽 {meal.CuisineName}");
            if (!string.IsNullOrEmpty(meal.Description))
                headerParts.Add(meal.Description);

            AddAiMessage(string.Join("  ·  ", headerParts));

            // Sastojci kartice
            var ingredientsCard = BuildIngredientsCard(meal.Ingredients, suggestion.Missing, suggestion.Substitutes, _selectedServings);
            ChatContainer.Children.Add(ingredientsCard);

            // Instrukcije
            var steps = ParseInstructions(meal.Instructions);
            if (steps.Count > 0)
            {
                AddAiMessage("📋 Priprema:");
                var stepsCard = BuildStepsCard(steps);
                ChatContainer.Children.Add(stepsCard);
            }

            ScheduleScroll();

            // Akcioni gumbi: sačuvaj, podijeli, re-roll, počni ispočetka
            await Task.Delay(300);
            var shareText = BuildShareText(suggestion.Name, meal.Ingredients, steps, _selectedServings);
            AddRecipeActionButtons(suggestion.Name, shareText);
        }

        private void AddRecipeActionButtons(string mealName, string shareText)
        {
            var stack = new VerticalStackLayout { Spacing = 8 };

            // Sačuvaj recept
            var saveBtn = new Button
            {
                Text            = "💾 Sačuvaj recept",
                BackgroundColor = GetColor("AppSurface"),
                TextColor       = GetColor("AppTextPrimary"),
                BorderColor     = GetColor("AppBorder"),
                BorderWidth     = 1,
                CornerRadius    = 10,
                HeightRequest   = 44,
                FontSize        = 13
            };
            saveBtn.Clicked += async (_, _) =>
            {
                saveBtn.IsEnabled = false;
                var ok = await _api.SaveRecipeAsync(mealName, shareText);
                saveBtn.Text      = ok ? "✅ Sačuvano" : "❌ Greška pri čuvanju";
            };
            stack.Children.Add(saveBtn);

            // Podijeli via Viber
            var shareBtn = new Button
            {
                Text            = "📤 Podijeli sa ukućanima",
                BackgroundColor = Color.FromArgb("#7360F2"),
                TextColor       = Colors.White,
                CornerRadius    = 10,
                HeightRequest   = 44,
                FontSize        = 13
            };
            shareBtn.Clicked += async (_, _) =>
            {
                await Share.RequestAsync(new ShareTextRequest
                {
                    Text  = shareText,
                    Title = mealName
                });
            };
            stack.Children.Add(shareBtn);

            // Re-roll dugme s padom cijene
            var nextCost = CalculateCost();
            var rerollLabel = $"🔄 Prikaži novo jelo ({nextCost} {(nextCost == 1 ? "poen" : "poena")})";
            var rerollBtn = new Button
            {
                Text            = rerollLabel,
                BackgroundColor = Color.FromArgb("#E63946"),
                TextColor       = Colors.White,
                CornerRadius    = 10,
                HeightRequest   = 44,
                FontSize        = 13
            };
            rerollBtn.Clicked += async (_, _) =>
            {
                rerollBtn.IsEnabled = false;
                await HandleReroll();
            };
            stack.Children.Add(rerollBtn);

            // Počni ispočetka
            var resetBtn = new Button
            {
                Text              = "🏠 Počni ispočetka",
                BackgroundColor   = Colors.Transparent,
                TextColor         = GetColor("AppTextHint"),
                CornerRadius      = 10,
                HeightRequest     = 36,
                FontSize          = 12
            };
            resetBtn.Clicked += async (_, _) =>
            {
                ChatContainer.Children.Clear();
                _selectedMealType = null;
                _selectedCuisine  = null;
                _selectedDietary  = null;
                _selectedServings = 2;
                _applyHealth      = false;
                _selectedAddons   = new();
                await StartWizard();
            };
            stack.Children.Add(resetBtn);

            ChatContainer.Children.Add(stack);
            ScheduleScroll();
        }

        private void AddAddonChips()
        {
            var addons = new[]
            {
                ("🍲 Supa",     "soup"),
                ("🥗 Salata",   "salad"),
                ("🫕 Predjelo", "starter"),
                ("🍞 Hljeb",    "bread"),
                ("🍰 Desert",   "dessert"),
                ("🍎 Snack",    "snack"),
            };

            var chipWrap = new FlexLayout
            {
                Wrap           = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                Direction      = Microsoft.Maui.Layouts.FlexDirection.Row,
                JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start,
                AlignItems     = Microsoft.Maui.Layouts.FlexAlignItems.Start,
            };

            bool picked = false;
            foreach (var (label, key) in addons)
            {
                var chip = new Border
                {
                    BackgroundColor = GetColor("AppBackground"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                    Stroke          = GetColor("AppBorder"),
                    StrokeThickness = 1.5,
                    Padding         = new Thickness(14, 8),
                    Margin          = new Thickness(0, 0, 6, 6),
                    Content         = new Label { Text = label, FontSize = 13, TextColor = GetColor("AppTextPrimary") }
                };
                var k = key; var l = label;
                chip.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                    {
                        if (picked) return;
                        picked = true;
                        chip.BackgroundColor = Color.FromArgb("#1AE63946");
                        chip.Stroke          = Color.FromArgb("#E63946");
                        ((Label)chip.Content!).TextColor = Color.FromArgb("#E63946");
                        foreach (var ch in chipWrap.Children)
                            if (ch is Border b && b != chip) b.Opacity = 0.35;
                        AddUserChoice(l);
                        await ShowAddonFlow(k, l);
                    })
                });
                chipWrap.Children.Add(chip);
            }

            ChatContainer.Children.Add(chipWrap);
            ScheduleScroll();
        }

        private async Task ShowAddonFlow(string addonType, string addonLabel)
        {
            if (_pointsBalance < COST_ADDON)
            {
                AddAiMessage($"😕 Nemaš dovoljno poena za {addonLabel} ({COST_ADDON} poen). Uploaduj račun da zaradiš poene!");
                return;
            }

            AddAiMessage($"💰 {addonLabel} košta **{COST_ADDON} poen**.\nTvoje stanje: {_pointsBalance} poena.");
            await Task.Delay(150);

            AddChoiceButtons(new (string, Func<Task>)[]
            {
                ($"✅ Da, nastavi ({COST_ADDON} poen)", async () =>
                {
                    AddUserChoice("Nastavi");
                    var deduct = await _api.DeductPointsAsync(COST_ADDON, $"chef_addon_{addonType}");
                    if (!deduct.Success) { AddAiMessage($"😕 {deduct.Message}"); return; }
                    _pointsBalance = deduct.NewTotal;
                    UpdatePointsBadge(_pointsBalance);
                    _selectedMealType = addonType;
                    _rerollCount = 0;
                    await ShowCuisineStep();
                }),
                ("✕ Odustani", async () =>
                {
                    AddUserChoice("Odustani");
                    await Task.CompletedTask;
                })
            });
        }

        private async Task HandleReroll()
        {
            var cost = CalculateCost();
            if (cost > 0)
            {
                if (_pointsBalance < cost)
                {
                    AddAiMessage($"😕 Nemaš dovoljno poena ({cost} poena). Uploaduj račun da zaradiš poene!");
                    return;
                }
                var deduct = await _api.DeductPointsAsync(cost, "chef_reroll");
                if (!deduct.Success)
                {
                    AddAiMessage($"😕 {deduct.Message}");
                    return;
                }
                _pointsBalance = deduct.NewTotal;
                UpdatePointsBadge(_pointsBalance);
            }
            // Vrati na odabir kuhinje (ista ishrana i tip obroka, nova kuhinja)
            await ShowCuisineStep();
        }

        private static string BuildShareText(string mealName, List<MealIngredientDto> ingredients, List<string> steps, int servings)
        {
            var servingsWord = servings == 1 ? "osobu" : servings < 5 ? "osobe" : "osoba";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"🍽 {mealName}");
            sb.AppendLine($"(za {servings} {servingsWord})");
            sb.AppendLine();
            sb.AppendLine("🧾 Sastojci:");
            foreach (var ing in ingredients)
            {
                var amount    = ing.Amount * servings;
                var amountStr = amount > 0 ? $"{amount:0.##} {ing.Unit}" : ing.Unit;
                sb.AppendLine($"• {ing.Name} - {amountStr}");
            }
            if (steps.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("📋 Priprema:");
                for (int i = 0; i < steps.Count; i++)
                    sb.AppendLine($"{i + 1}. {steps[i]}");
            }
            sb.AppendLine();
            sb.Append("Napopustu.me 🛒");
            return sb.ToString();
        }

        private Border BuildIngredientsCard(List<MealIngredientDto> ingredients, List<string> missing, List<string>? substitutes = null, int servings = 1)
        {
            var substituteSet = substitutes?
                .Select(s => s.ToLowerInvariant())
                .ToHashSet() ?? new HashSet<string>();

            var stack = new VerticalStackLayout { Spacing = 4 };
            var servingsText = servings > 1 ? $"  ({servings} osobe)" : "";
            stack.Add(new Label
            {
                Text           = $"🧾 Sastojci:{servingsText}",
                FontSize       = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor      = GetColor("AppTextPrimary"),
                Margin         = new Thickness(0, 0, 0, 4)
            });

            foreach (var ing in ingredients)
            {
                var isMissing    = missing.Any(m => string.Equals(m, ing.Name, StringComparison.OrdinalIgnoreCase));
                var isSubstitute = !isMissing && substituteSet.Contains(ing.Name.ToLowerInvariant());

                var scaledAmount = ing.Amount * servings;
                var amountText = scaledAmount > 0
                    ? $"{scaledAmount:0.##} {ing.Unit}"
                    : ing.Unit;

                var row = new Grid { ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(18) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                }, ColumnSpacing = 6 };

                var (icon, iconColor, nameColor) = isMissing
                    ? ("⚠️", Color.FromArgb("#FF9800"), Color.FromArgb("#FF9800"))
                    : isSubstitute
                        ? ("~", Color.FromArgb("#FFC107"), Color.FromArgb("#FFC107"))
                        : ("✓", Color.FromArgb("#4CAF50"), GetColor("AppTextPrimary"));

                row.Add(new Label
                {
                    Text      = icon,
                    FontSize  = 12,
                    TextColor = iconColor,
                    VerticalOptions = LayoutOptions.Center
                });

                var nameLabel = new Label
                {
                    Text      = ing.IsOptional ? $"{ing.Name} (opciono)" : ing.Name,
                    FontSize  = 12.5,
                    TextColor = nameColor,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(nameLabel, 1);

                var amtLabel = new Label
                {
                    Text      = amountText,
                    FontSize  = 12,
                    TextColor = GetColor("AppTextHint"),
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(amtLabel, 2);

                row.Add(nameLabel);
                row.Add(amtLabel);
                stack.Add(row);
            }

            return new Border
            {
                BackgroundColor = GetColor("AppSurface"),
                StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Stroke          = GetColor("AppBorder"),
                StrokeThickness = 1,
                Padding         = new Thickness(14, 12),
                Content         = stack
            };
        }

        private Border BuildStepsCard(List<string> steps)
        {
            var stack = new VerticalStackLayout { Spacing = 10 };

            for (int i = 0; i < steps.Count; i++)
            {
                var row = new Grid { ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(24) },
                    new ColumnDefinition { Width = GridLength.Star }
                }, ColumnSpacing = 8 };

                var numBadge = new Border
                {
                    BackgroundColor = Color.FromArgb("#E63946"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Stroke          = Colors.Transparent,
                    WidthRequest    = 22,
                    HeightRequest   = 22,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions   = LayoutOptions.Start,
                    Padding         = new Thickness(0),
                    Content         = new Label
                    {
                        Text                = $"{i + 1}",
                        FontSize            = 11,
                        FontAttributes      = FontAttributes.Bold,
                        TextColor           = Colors.White,
                        HorizontalOptions   = LayoutOptions.Center,
                        VerticalOptions     = LayoutOptions.Center
                    }
                };

                var stepLabel = new Label
                {
                    Text          = steps[i],
                    FontSize      = 13,
                    TextColor     = GetColor("AppTextPrimary"),
                    LineBreakMode = LineBreakMode.WordWrap
                };
                Grid.SetColumn(stepLabel, 1);

                row.Add(numBadge);
                row.Add(stepLabel);
                stack.Add(row);
            }

            return new Border
            {
                BackgroundColor = GetColor("AppSurface"),
                StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Stroke          = Color.FromArgb("#E63946"),
                StrokeThickness = 1,
                Padding         = new Thickness(14, 14),
                Content         = stack
            };
        }

        private static List<string> ParseInstructions(string? json)
        {
            if (string.IsNullOrEmpty(json)) return new();
            try
            {
                var arr = JsonSerializer.Deserialize<List<string>>(json);
                return arr ?? new();
            }
            catch { return new(); }
        }

        // ── UI helperi ───────────────────────────────────────────────────────────

        private Border AddAiMessage(string text)
        {
            var label = new Label
            {
                Text          = text,
                FontSize      = 13.5,
                TextColor     = GetColor("AppTextPrimary"),
                LineBreakMode = LineBreakMode.WordWrap
            };

            var bubble = new Border
            {
                BackgroundColor = GetColor("AppSurface"),
                StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                    { CornerRadius = new CornerRadius(4, 16, 16, 16) },
                Stroke          = GetColor("AppBorder"),
                StrokeThickness = 1,
                Padding         = new Thickness(14, 10),
                HorizontalOptions = LayoutOptions.Start,
                MaximumWidthRequest = 340
            };
            bubble.Content = label;
            ChatContainer.Children.Add(bubble);
            ScheduleScroll();
            return bubble;
        }

        private void AddUserChoice(string text)
        {
            var label = new Label
            {
                Text          = text,
                FontSize      = 13,
                TextColor     = Colors.White,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.WordWrap
            };

            var bubble = new Border
            {
                BackgroundColor   = Color.FromArgb("#E63946"),
                StrokeShape       = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                    { CornerRadius = new CornerRadius(16, 4, 16, 16) },
                Stroke            = Colors.Transparent,
                Padding           = new Thickness(14, 10),
                HorizontalOptions = LayoutOptions.End,
                MaximumWidthRequest = 280
            };
            bubble.Content = label;
            ChatContainer.Children.Add(bubble);
            ScheduleScroll();
        }

        private void AddChipGrid((string label, string? key)[] options, Func<string?, string, Task> onSelect)
        {
            var grid = new FlexLayout
            {
                Wrap            = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                JustifyContent  = Microsoft.Maui.Layouts.FlexJustify.Start,
                AlignItems      = Microsoft.Maui.Layouts.FlexAlignItems.Start,
                Direction       = Microsoft.Maui.Layouts.FlexDirection.Row
            };

            bool selected = false;

            foreach (var (lbl, key) in options)
            {
                var chip = new Border
                {
                    BackgroundColor = GetColor("AppBackground"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                    Stroke          = GetColor("AppBorder"),
                    StrokeThickness = 1,
                    Padding         = new Thickness(14, 8),
                    Margin          = new Thickness(0, 0, 6, 6)
                };
                chip.Content = new Label
                {
                    Text      = lbl,
                    FontSize  = 13,
                    TextColor = GetColor("AppTextPrimary")
                };

                var tap  = new TapGestureRecognizer();
                var capLbl = lbl;
                var capKey = key;

                tap.Tapped += async (_, _) =>
                {
                    if (selected) return;
                    selected = true;

                    // Vizuelni feedback — označi odabrani
                    chip.BackgroundColor = Color.FromArgb("#E63946");
                    chip.Stroke          = Color.FromArgb("#E63946");
                    if (chip.Content is Label cl) cl.TextColor = Colors.White;

                    // Deaktiviraj ostale chipove u gridi
                    foreach (var child in grid.Children)
                        if (child is Border b && b != chip) b.Opacity = 0.35;

                    await Task.Delay(150);
                    await onSelect(capKey, capLbl);
                };
                chip.GestureRecognizers.Add(tap);
                grid.Children.Add(chip);
            }

            ChatContainer.Children.Add(grid);
            ScheduleScroll();
        }

        private void AddCuisineChipGrid((string label, string? key)[] options, Func<string?, string, Task> onSelect)
        {
            var grid = new FlexLayout
            {
                Wrap           = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start,
                AlignItems     = Microsoft.Maui.Layouts.FlexAlignItems.Start,
                Direction      = Microsoft.Maui.Layouts.FlexDirection.Row
            };

            bool selected = false;

            foreach (var (lbl, key) in options)
            {
                _cuisineAvail.TryGetValue(key ?? "", out var avail);

                // Boja čipa prema dostupnosti
                Color strokeColor;
                string availLabel;
                float opacity = 1f;

                if (key == null) // Iznenadi me
                {
                    strokeColor = GetColor("AppBorder");
                    availLabel  = "";
                }
                else if (avail == null || (avail.Available == 0 && avail.AlmostAvailable == 0))
                {
                    strokeColor = GetColor("AppBorder");
                    availLabel  = "○ fali dosta";
                    opacity     = 0.55f;
                }
                else if (avail.Available >= 3)
                {
                    strokeColor = Color.FromArgb("#4CAF50");
                    availLabel  = $"🟢 {avail.Available} odmah";
                }
                else if (avail.Available >= 1)
                {
                    strokeColor = Color.FromArgb("#4CAF50");
                    availLabel  = $"🟢 {avail.Available}  🟡 {avail.AlmostAvailable}";
                }
                else
                {
                    strokeColor = Color.FromArgb("#FF9800");
                    availLabel  = $"🟡 {avail.AlmostAvailable} blizu";
                }

                var inner = new VerticalStackLayout { Spacing = 2 };
                inner.Add(new Label
                {
                    Text      = lbl,
                    FontSize  = 13,
                    TextColor = GetColor("AppTextPrimary")
                });
                if (!string.IsNullOrEmpty(availLabel))
                    inner.Add(new Label
                    {
                        Text      = availLabel,
                        FontSize  = 10,
                        TextColor = strokeColor
                    });

                var chip = new Border
                {
                    BackgroundColor = GetColor("AppBackground"),
                    StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                    Stroke          = strokeColor,
                    StrokeThickness = 1.5,
                    Padding         = new Thickness(14, 8),
                    Margin          = new Thickness(0, 0, 6, 6),
                    Opacity         = opacity,
                    Content         = inner
                };

                var tap    = new TapGestureRecognizer();
                var capLbl = lbl;
                var capKey = key;

                tap.Tapped += async (_, _) =>
                {
                    if (selected) return;
                    selected = true;
                    chip.BackgroundColor = Color.FromArgb("#E63946");
                    chip.Stroke          = Color.FromArgb("#E63946");
                    foreach (var ch in inner.Children.OfType<Label>())
                        ch.TextColor = Colors.White;
                    foreach (var child in grid.Children)
                        if (child is Border b && b != chip) b.Opacity = 0.35;
                    await Task.Delay(150);
                    await onSelect(capKey, capLbl);
                };
                chip.GestureRecognizers.Add(tap);
                grid.Children.Add(chip);
            }

            ChatContainer.Children.Add(grid);
            ScheduleScroll();
        }

        private void AddChoiceButtons((string label, Func<Task> action)[] choices)
        {
            var stack = new VerticalStackLayout { Spacing = 8 };
            bool chosen = false;

            foreach (var (lbl, action) in choices)
            {
                var btn = new Button
                {
                    Text            = lbl,
                    BackgroundColor = GetColor("AppSurface"),
                    TextColor       = GetColor("AppTextPrimary"),
                    BorderColor     = GetColor("AppBorder"),
                    BorderWidth     = 1,
                    CornerRadius    = 10,
                    HeightRequest   = 44,
                    FontSize        = 13
                };

                var capAction = action;
                btn.Clicked += async (_, _) =>
                {
                    if (chosen) return;
                    chosen = true;
                    btn.BackgroundColor = Color.FromArgb("#E63946");
                    btn.TextColor       = Colors.White;
                    foreach (var child in stack.Children)
                        if (child is Button b && b != btn) b.Opacity = 0.3;
                    await Task.Delay(150);
                    await capAction();
                };
                stack.Children.Add(btn);
            }

            ChatContainer.Children.Add(stack);
            ScheduleScroll();
        }

        private View AddTypingIndicator()
        {
            var dots = new ActivityIndicator
            {
                IsRunning       = true,
                Color           = Color.FromArgb("#E63946"),
                HorizontalOptions = LayoutOptions.Start,
                Scale           = 0.7
            };
            var wrapper = new Border
            {
                BackgroundColor   = GetColor("AppSurface"),
                StrokeShape       = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Stroke            = GetColor("AppBorder"),
                Padding           = new Thickness(14, 10),
                HorizontalOptions = LayoutOptions.Start,
                Content           = dots
            };
            ChatContainer.Children.Add(wrapper);
            ScheduleScroll();
            return wrapper;
        }

        private void TrimChildrenTo(int count)
        {
            while (ChatContainer.Children.Count > count)
                ChatContainer.Children.RemoveAt(ChatContainer.Children.Count - 1);
        }

        private void AddBackButton(string label, Func<Task> action)
        {
            var btn = new Button
            {
                Text              = label,
                BackgroundColor   = GetColor("AppSurface"),
                TextColor         = GetColor("AppTextSecondary"),
                BorderColor       = GetColor("AppBorder"),
                BorderWidth       = 1,
                CornerRadius      = 8,
                FontSize          = 12,
                HeightRequest     = 34,
                Padding           = new Thickness(12, 0),
                Margin            = new Thickness(0, 4, 0, 4),
                HorizontalOptions = LayoutOptions.Start
            };
            bool used = false;
            btn.Clicked += async (_, _) =>
            {
                if (used) return;
                used = true;
                await action();
            };
            ChatContainer.Children.Add(btn);
            ScheduleScroll();
        }

        // ── Frižider popup ───────────────────────────────────────────────────────

        private async void OnFridgeTapped(object sender, TappedEventArgs e)
        {
            if (!_fridgeItems.Any())
            {
                await DisplayAlert("Frižider", "Frižider ti je prazan. Dodaj namirnice skeniranjem računa.", "OK");
                return;
            }

            var names = _fridgeItems
                .Select(f => f.ProductName ?? f.NazivStavke ?? "")
                .Where(n => !string.IsNullOrEmpty(n))
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            await DisplayAlert("🧊 Namirnice u frižideru",
                string.Join("\n", names.Select((n, i) => $"{i + 1}. {n}")),
                "Zatvori");
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        // Debounced scroll — samo jedan pending u isto vrijeme, bez double.MaxValue (crni ekran)
        private void ScheduleScroll()
        {
            if (_scrollPending) return;
            _scrollPending = true;
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(120), () =>
            {
                _scrollPending = false;
                if (ChatContainer.Children.LastOrDefault() is View last)
                    _ = ChatScroll.ScrollToAsync(last, ScrollToPosition.End, animated: true);
            });
        }

        private Color GetColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }

        private bool HasRestrictions(UserHealthDto h) =>
            h.HasDiabetes || h.IsVegetarian || h.IsVegan ||
            h.IsLactoseIntolerant || h.IsGlutenIntolerant ||
            !string.IsNullOrEmpty(h.Allergies);

        private string BuildRestrictionsList(UserHealthDto h)
        {
            var items = new List<string>();
            if (h.HasDiabetes)          items.Add("🩺 Dijabetičar");
            if (h.IsVegan)              items.Add("🌱 Vegan");
            else if (h.IsVegetarian)    items.Add("🌿 Vegetarijanac");
            if (h.IsLactoseIntolerant)  items.Add("🥛 Netolerancija na laktozu");
            if (h.IsGlutenIntolerant)   items.Add("🌾 Netolerancija na gluten");
            if (!string.IsNullOrEmpty(h.Allergies)) items.Add($"⚠️ Alergije: {h.Allergies}");
            return string.Join("\n", items.Select(i => $"  • {i}"));
        }
    }
}
