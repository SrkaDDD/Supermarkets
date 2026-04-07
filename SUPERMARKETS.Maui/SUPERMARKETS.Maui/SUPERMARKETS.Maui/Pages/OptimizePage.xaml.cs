using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    [QueryProperty(nameof(StartMode), "mode")]
    public partial class OptimizePage : ContentPage
    {
        private readonly ApiService _api;
        private readonly ShoppingCartService _cart;
        private readonly FamilyCartService _family;

        private OptimizeResponse? _personalResult;
        private FamilyOptimizeResponse? _familyResult;
        private string _mode = "cheapest";
        private bool _cartChanged = false;
        private bool _isFamily = false;
        private bool _needsReload = false;
        private bool _isShowingImage = false;

        private readonly Dictionary<int, Label> _productNameLabels = new();
        private double? _userLat;
        private double? _userLon;
        private double? _radiusKm;

        public string StartMode
        {
            set
            {
                var newFamily = value == "family";
                if (newFamily != _isFamily)
                    _needsReload = true;
                _isFamily = newFamily;
            }
        }

        public OptimizePage(ApiService api, ShoppingCartService cart, FamilyCartService family)
        {
            InitializeComponent();
            _api = api;
            _cart = cart;
            _family = family;
            _cart.CartChanged += () => _cartChanged = true;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SwitchTabUI(_isFamily);
        }

        // OnNavigatedTo fires AFTER QueryProperty values are applied — safe for mode detection
        protected override void OnNavigatedTo(NavigatedToEventArgs args)
        {
            base.OnNavigatedTo(args);
            SwitchTabUI(_isFamily);

            var shouldReload = _needsReload || _cartChanged ||
                (_isFamily ? _familyResult == null : _personalResult == null);

            if (shouldReload)
            {
                _cartChanged = false;
                _needsReload = false;
                _ = LoadOptimization();
            }
        }

        // ── Tab switching ────────────────────────────────────────────────────

        private async void OnMyTabTapped(object sender, TappedEventArgs e)
        {
            if (_isFamily)
            {
                _isFamily = false;
                SwitchTabUI(false);
                if (_personalResult == null || _cartChanged)
                    await LoadOptimization();
                else
                    ShowPersonalResult();
            }
        }

        private async void OnFamilyTabTapped(object sender, TappedEventArgs e)
        {
            if (!_isFamily)
            {
                _isFamily = true;
                SwitchTabUI(true);
                if (_familyResult == null)
                    await LoadOptimization();
                else
                    ShowFamilyResult(_familyResult);
            }
        }

        private void SwitchTabUI(bool toFamily)
        {
            TabMyBorder.BackgroundColor = toFamily
                ? GetAppColor("AppBorder") : Color.FromArgb("#E63946");
            TabFamilyBorder.BackgroundColor = toFamily
                ? Color.FromArgb("#E63946") : GetAppColor("AppBorder");

            if (TabMyBorder.Content is Label myLbl)
                myLbl.TextColor = toFamily ? GetAppColor("AppTextSecondary") : Colors.White;
            if (TabFamilyBorder.Content is Label famLbl)
                famLbl.TextColor = toFamily ? Colors.White : GetAppColor("AppTextSecondary");

            AssignPanel.IsVisible = toFamily;
        }

        private async void OnAssignToggleChanged(object sender, ToggledEventArgs e)
        {
            _familyResult = null;
            await LoadFamilyOptimization();
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private async Task LoadOptimization()
        {
            if (_isFamily)
                await LoadFamilyOptimization();
            else
                await LoadPersonalOptimization();
        }

        private async Task LoadPersonalOptimization()
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(token))
                _api.SetToken(token);

            if (!_cart.Items.Any())
            {
                await DisplayAlert("Prazna lista",
                    "Dodaj proizvode u listu prije optimizacije.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(token))
            {
                var prompt = new LoginPromptPage();
                var tcs = new TaskCompletionSource<string>();
                prompt.ResultSelected += async (result) =>
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await Navigation.PopModalAsync(true);
                        tcs.TrySetResult(result);
                    });
                };
                await Navigation.PushModalAsync(prompt, true);
                var promptResult = await tcs.Task;
                if (promptResult == "login" || promptResult == "register")
                {
                    await SecureStorage.SetAsync("redirect_after_login", "optimize");
                    await Shell.Current.GoToAsync("//login");
                }
                return;
            }

            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            SavingsPanel.IsVisible = false;
            StoresContainer.Children.Clear();
            _productNameLabels.Clear();

            try
            {
                var productIds = _cart.GetProductIds();
                var radiusKm = SettingsPage.GetSavedRadius();
                var sellerIds = SettingsPage.GetSavedSellerIds();

                FilterInfoLabel.Text = $"📍 Radius: {(int)radiusKm} km" +
                    (sellerIds.Any() ? $" • {sellerIds.Count} prodavnic(a)" : " • Sve prodavnice");
                FilterInfoLabel.IsVisible = true;

                _radiusKm = radiusKm;
                double? lat = null, lon = null;
                try
                {
                    var location = await Geolocation.GetLocationAsync(new GeolocationRequest
                    {
                        DesiredAccuracy = GeolocationAccuracy.Medium,
                        Timeout = TimeSpan.FromSeconds(10)
                    }) ?? await Geolocation.GetLastKnownLocationAsync();

                    if (location != null)
                    {
                        lat = location.Latitude;
                        lon = location.Longitude;
                        _userLat = lat;
                        _userLon = lon;
                    }
                }
                catch
                {
                    FilterInfoLabel.Text += " • GPS nedostupan";
                }

                _personalResult = await _api.OptimizeAsync(
                    productIds,
                    latitude: lat,
                    longitude: lon,
                    radiusKm: lat.HasValue ? radiusKm : null,
                    sellerIds: sellerIds.Any() ? sellerIds : null);

                if (_personalResult == null || _isFamily) return;

                if (_personalResult.NoStoresInRadius)
                {
                    StoresContainer.Children.Add(new Label
                    {
                        Text = $"📍 Nema prodavnica u radijusu od {(int)radiusKm} km.\nPovećaj radius u Postavkama.",
                        FontSize = 14,
                        TextColor = Color.FromArgb("#FF9800"),
                        HorizontalOptions = LayoutOptions.Center,
                        HorizontalTextAlignment = TextAlignment.Center,
                        Margin = new Thickness(0, 32)
                    });
                    return;
                }

                ShowPersonalResult();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
            finally
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            }
        }

        private async Task LoadFamilyOptimization()
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(token))
                _api.SetToken(token);

            if (string.IsNullOrEmpty(token))
            {
                await SecureStorage.SetAsync("redirect_after_login", "optimize");
                await Shell.Current.GoToAsync("//login");
                return;
            }

            await _family.RefreshAsync();

            if (!_family.Items.Any())
            {
                SavingsPanel.IsVisible = false;
                StoresContainer.Children.Clear();
                StoresContainer.Children.Add(new Label
                {
                    Text = "Zajednička korpa je prazna.",
                    FontSize = 14,
                    TextColor = GetAppColor("AppTextHint"),
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 32)
                });
                return;
            }

            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            SavingsPanel.IsVisible = false;
            FilterInfoLabel.IsVisible = false;
            StoresContainer.Children.Clear();

            try
            {
                List<string>? memberIds = null;
                if (AssignToggle.IsToggled && _family.CurrentGroup != null)
                {
                    memberIds = _family.CurrentGroup.Members
                        .Select(m => m.UserId)
                        .ToList();
                }

                _familyResult = await _api.OptimizeFamilyCartAsync(memberIds: memberIds);

                if (_familyResult == null)
                {
                    StoresContainer.Children.Add(new Label
                    {
                        Text = "Optimizacija nije uspjela. Pokušaj ponovo.",
                        FontSize = 14,
                        TextColor = GetAppColor("AppTextHint"),
                        HorizontalOptions = LayoutOptions.Center,
                        Margin = new Thickness(0, 32)
                    });
                    return;
                }

                if (_familyResult.NoStoresInRadius)
                {
                    StoresContainer.Children.Add(new Label
                    {
                        Text = "Nema prodavnica u zadatom radijusu.",
                        FontSize = 14,
                        TextColor = Color.FromArgb("#FF9800"),
                        HorizontalOptions = LayoutOptions.Center,
                        Margin = new Thickness(0, 32)
                    });
                    return;
                }

                ShowFamilyResult(_familyResult);

                if (_familyResult.MissingProducts.Any())
                {
                    await DisplayAlert("Napomena",
                        $"{_familyResult.MissingProducts.Count} proizvod(a) nije pronađen u ni jednoj prodavnici.",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
            finally
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            }
        }

        // ── Show results ─────────────────────────────────────────────────────

        private void ShowPersonalResult()
        {
            if (_personalResult == null) return;

            var optimizeResult = _mode == "cheapest"
                ? _personalResult.CheapestPerProduct
                : _personalResult.MinStores;

            if (optimizeResult == null) return;

            var realTotal = optimizeResult.Stores
                .SelectMany(s => s.Items)
                .Sum(i => {
                    var cartItem = _cart.Items.FirstOrDefault(c => c.ProductId == i.ProductId);
                    return i.Price * (cartItem?.Quantity ?? 1);
                });

            SavingsPanel.IsVisible = true;
            TotalOptimizedLabel.Text = $"{realTotal:F2} €";
            var savings = _personalResult.SavingsVsSingleStore;
            SavingsHeaderLabel.Text = "Ušteda";
            if (savings > 0)
            {
                SavingsColumn.IsVisible = true;
                SavingsLabel.Text = $"-{savings:F2} €";
                var baseline = _personalResult.SavingsBaselineName
                    ?? _personalResult.SingleStore?.StoreName
                    ?? "najskuplja opcija";
                SingleStoreLabel.Text = $"vs {baseline}";
            }
            else
            {
                SavingsColumn.IsVisible = false;
            }

            StoresContainer.Children.Clear();
            _productNameLabels.Clear();

            foreach (var store in optimizeResult.Stores)
            {
                var storeCard = new Border
                {
                    BackgroundColor = GetAppColor("AppSurface"),
                    Padding = new Thickness(16),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Stroke = GetAppColor("AppBorder"),
                    StrokeThickness = 1,
                    Margin = new Thickness(0)
                };

                var storeLayout = new VerticalStackLayout { Spacing = 8 };

                var header = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Auto }
                    }
                };

                var storeRealTotal = store.Items.Sum(i => {
                    var cartItem = _cart.Items.FirstOrDefault(c => c.ProductId == i.ProductId);
                    return i.Price * (cartItem?.Quantity ?? 1);
                });

                var storeName = new Label
                {
                    Text = $"🏪 {store.SellerName}",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = GetAppColor("AppTextPrimary"),
                    VerticalOptions = LayoutOptions.Center
                };

                var storeTotal = new Label
                {
                    Text = $"{storeRealTotal:F2} €",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#E63946"),
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center
                };

                var sellerId = store.SellerId;
                var sellerName = store.SellerName;
                var mapBtn = new Button
                {
                    Text = "📍",
                    FontSize = 16,
                    BackgroundColor = Colors.Transparent,
                    Padding = new Thickness(4, 0),
                    WidthRequest = 36,
                    HeightRequest = 36,
                    VerticalOptions = LayoutOptions.Center
                };
                mapBtn.Clicked += async (s, e) =>
                {
                    var locations = await _api.GetSellerLocationsAsync(sellerId, _userLat, _userLon, _radiusKm);
                    if (locations == null || !locations.Any())
                    {
                        await DisplayAlert("Mapa", "Nema dostupnih lokacija.", "OK");
                        return;
                    }
                    await Navigation.PushModalAsync(new MapPage(sellerName, locations, _userLat, _userLon));
                };

                Grid.SetColumn(storeTotal, 1);
                Grid.SetColumn(mapBtn, 2);
                header.Children.Add(storeName);
                header.Children.Add(storeTotal);
                header.Children.Add(mapBtn);
                storeLayout.Children.Add(header);
                storeLayout.Children.Add(new BoxView { Color = GetAppColor("AppBorder"), HeightRequest = 1 });

                foreach (var item in store.Items)
                {
                    var cartItem = _cart.Items.FirstOrDefault(i => i.ProductId == item.ProductId);
                    var quantity = cartItem?.Quantity ?? 1;
                    var totalPrice = item.Price * quantity;
                    var isPurchased = cartItem?.IsPurchased ?? false;

                    // Layout: [image 44] | [name + qty] | [price + checkbox]
                    var itemGrid = new Grid
                    {
                        Padding = new Thickness(0, 4),
                        ColumnDefinitions =
                        {
                            new ColumnDefinition { Width = new GridLength(46) },
                            new ColumnDefinition { Width = GridLength.Star },
                            new ColumnDefinition { Width = GridLength.Auto }
                        },
                        ColumnSpacing = 8
                    };
                    itemGrid.Opacity = isPurchased ? 0.5 : 1.0;

                    // Image (clickable for fullscreen)
                    var pid = item.ProductId;
                    var img = new Image
                    {
                        Source = new UriImageSource
                        {
                            Uri = new Uri($"https://api.napopustu.me/api/product/{pid}/photo"),
                            CacheValidity = TimeSpan.FromDays(7)
                        },
                        WidthRequest = 44, HeightRequest = 44,
                        Aspect = Aspect.AspectFit,
                        VerticalOptions = LayoutOptions.Center
                    };
                    var imgTap = new TapGestureRecognizer();
                    imgTap.Tapped += async (s, e) => await ShowProductImageFullscreen(pid);
                    img.GestureRecognizers.Add(imgTap);

                    // Middle: name + qty
                    var midStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                    var nameLabel = new Label
                    {
                        Text = item.ProductName, FontSize = 13,
                        TextColor = isPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary"),
                        TextDecorations = isPurchased ? TextDecorations.Strikethrough : TextDecorations.None,
                        MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation
                    };
                    _productNameLabels[item.ProductId] = nameLabel;
                    midStack.Children.Add(nameLabel);
                    midStack.Children.Add(new Label
                    {
                        Text = $"{quantity} × {item.Price:F2} €", FontSize = 11,
                        TextColor = GetAppColor("AppTextHint")
                    });

                    // Right: price + checkbox
                    var checkbox = new Border
                    {
                        WidthRequest = 26, HeightRequest = 26,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
                        Stroke = Color.FromArgb("#E63946"), StrokeThickness = 2,
                        BackgroundColor = isPurchased ? Color.FromArgb("#E63946") : Colors.Transparent,
                        HorizontalOptions = LayoutOptions.Center
                    };
                    var checkLabel = new Label
                    {
                        Text = "✓", FontSize = 14, FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
                        IsVisible = isPurchased
                    };
                    checkbox.Content = checkLabel;

                    var priceLabel = new Label
                    {
                        Text = $"{totalPrice:F2} €", FontSize = 14, FontAttributes = FontAttributes.Bold,
                        TextColor = isPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary"),
                        HorizontalOptions = LayoutOptions.End
                    };

                    var rightStack = new VerticalStackLayout
                    {
                        Spacing = 4,
                        HorizontalOptions = LayoutOptions.End,
                        VerticalOptions = LayoutOptions.Center
                    };
                    rightStack.Children.Add(priceLabel);
                    rightStack.Children.Add(checkbox);

                    Grid.SetColumn(midStack, 1);
                    Grid.SetColumn(rightStack, 2);
                    itemGrid.Children.Add(img);
                    itemGrid.Children.Add(midStack);
                    itemGrid.Children.Add(rightStack);

                    // Tap checkbox to toggle purchased
                    var checkboxTap = new TapGestureRecognizer();
                    checkboxTap.Tapped += (s, e) =>
                    {
                        var ci = _cart.Items.FirstOrDefault(i => i.ProductId == pid);
                        if (ci == null) return;
                        ci.IsPurchased = !ci.IsPurchased;
                        checkbox.BackgroundColor = ci.IsPurchased ? Color.FromArgb("#E63946") : Colors.Transparent;
                        checkLabel.IsVisible = ci.IsPurchased;
                        nameLabel.TextDecorations = ci.IsPurchased ? TextDecorations.Strikethrough : TextDecorations.None;
                        nameLabel.TextColor = ci.IsPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary");
                        priceLabel.TextColor = ci.IsPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary");
                        itemGrid.Opacity = ci.IsPurchased ? 0.5 : 1.0;
                    };
                    checkbox.GestureRecognizers.Add(checkboxTap);

                    storeLayout.Children.Add(itemGrid);
                    storeLayout.Children.Add(new BoxView { Color = GetAppColor("AppBorder"), HeightRequest = 1 });
                }

                storeCard.Content = storeLayout;
                StoresContainer.Children.Add(storeCard);
            }

            if (_personalResult.MissingProducts.Any())
            {
                StoresContainer.Children.Add(new Label
                {
                    Text = $"⚠️ Nedostaju ID-evi: {string.Join(", ", _personalResult.MissingProducts)}",
                    FontSize = 13, TextColor = Color.FromArgb("#FF9800"),
                    Margin = new Thickness(0, 8, 0, 0)
                });
            }
        }

        private readonly HashSet<int> _familyPurchasedItems = new();

        private void ShowFamilyResult(FamilyOptimizeResponse result)
        {
            StoresContainer.Children.Clear();

            var storeGroups = _mode == "minstores"
                ? result.StoreGroups.OrderByDescending(s => s.Items.Count).ToList()
                : result.StoreGroups.OrderBy(s => s.SellerName).ToList();

            // Calculate total from actual store subtotals (API's OptimizedTotal may differ)
            var grandTotal = result.StoreGroups.Sum(sg => sg.Subtotal);
            SavingsPanel.IsVisible = true;
            TotalOptimizedLabel.Text = $"{grandTotal:F2} €";
            SavingsColumn.IsVisible = true;
            if (result.SavingsVsSingleStore > 0)
            {
                SavingsHeaderLabel.Text = "Ušteda";
                SavingsLabel.Text = $"-{result.SavingsVsSingleStore:F2} €";
                var baseline = result.SavingsBaselineName
                    ?? result.CheapestSingleStore
                    ?? "najskuplja opcija";
                SingleStoreLabel.Text = $"vs {baseline}";
            }
            else
            {
                var n = result.StoreGroups.Count;
                SavingsHeaderLabel.Text = "Prodavnice";
                SavingsLabel.Text = n.ToString();
                SingleStoreLabel.Text = n == 1 ? "prodavnica" : "prodavnice";
            }

            foreach (var sg in storeGroups)
            {
                var storeCard = new Border
                {
                    BackgroundColor = GetAppColor("AppSurface"),
                    Padding = new Thickness(16),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Stroke = GetAppColor("AppBorder"),
                    StrokeThickness = 1,
                    Margin = new Thickness(0)
                };

                var storeLayout = new VerticalStackLayout { Spacing = 8 };

                var header = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    }
                };

                var nameStack = new VerticalStackLayout { Spacing = 2 };
                nameStack.Children.Add(new Label
                {
                    Text = $"🏪 {sg.SellerName}", FontSize = 16, FontAttributes = FontAttributes.Bold,
                    TextColor = GetAppColor("AppTextPrimary")
                });
                if (sg.AssignedMember != null)
                    nameStack.Children.Add(new Label
                    {
                        Text = $"→ {sg.AssignedMember.DisplayName}", FontSize = 12,
                        TextColor = Color.FromArgb("#E63946")
                    });
                if (!string.IsNullOrEmpty(sg.Address))
                    nameStack.Children.Add(new Label
                    {
                        Text = sg.Address, FontSize = 11,
                        TextColor = GetAppColor("AppTextHint")
                    });

                var totalLabel = new Label
                {
                    Text = $"{sg.Subtotal:F2} €", FontSize = 18, FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#E63946"),
                    HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start
                };
                Grid.SetColumn(totalLabel, 1);

                header.Children.Add(nameStack);
                header.Children.Add(totalLabel);
                storeLayout.Children.Add(header);
                storeLayout.Children.Add(new BoxView { Color = GetAppColor("AppBorder"), HeightRequest = 1 });

                foreach (var item in sg.Items)
                {
                    // Unique key per store+product so same product in different stores tracks separately
                    var purchaseKey = sg.SellerId * 100000 + item.ProductId;
                    var isPurchased = _familyPurchasedItems.Contains(purchaseKey);

                    // Layout: [image 44] | [name + qty] | [price + checkbox]
                    var itemGrid = new Grid
                    {
                        Padding = new Thickness(0, 4),
                        ColumnDefinitions =
                        {
                            new ColumnDefinition { Width = new GridLength(46) },
                            new ColumnDefinition { Width = GridLength.Star },
                            new ColumnDefinition { Width = GridLength.Auto }
                        },
                        ColumnSpacing = 8
                    };
                    itemGrid.Opacity = isPurchased ? 0.5 : 1.0;

                    // Image
                    var fpid = item.ProductId;
                    var img = new Image
                    {
                        Source = new UriImageSource
                        {
                            Uri = new Uri($"https://api.napopustu.me/api/product/{fpid}/photo"),
                            CacheValidity = TimeSpan.FromDays(7)
                        },
                        WidthRequest = 44, HeightRequest = 44,
                        Aspect = Aspect.AspectFit,
                        VerticalOptions = LayoutOptions.Center
                    };
                    var imgTap = new TapGestureRecognizer();
                    imgTap.Tapped += async (s, e) => await ShowProductImageFullscreen(fpid);
                    img.GestureRecognizers.Add(imgTap);

                    // Middle: name + qty
                    var midStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                    var nameLabel = new Label
                    {
                        Text = item.ProductName, FontSize = 13,
                        TextColor = isPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary"),
                        TextDecorations = isPurchased ? TextDecorations.Strikethrough : TextDecorations.None,
                        MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation
                    };
                    var qtyText = item.TotalQuantity % 1 == 0
                        ? $"{(int)item.TotalQuantity} × {item.Price:F2} €"
                        : $"{item.TotalQuantity:G} × {item.Price:F2} €";
                    midStack.Children.Add(nameLabel);
                    midStack.Children.Add(new Label
                    {
                        Text = qtyText, FontSize = 11,
                        TextColor = GetAppColor("AppTextHint")
                    });

                    // Right: price + checkbox
                    var checkbox = new Border
                    {
                        WidthRequest = 26, HeightRequest = 26,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
                        Stroke = Color.FromArgb("#E63946"), StrokeThickness = 2,
                        BackgroundColor = isPurchased ? Color.FromArgb("#E63946") : Colors.Transparent,
                        HorizontalOptions = LayoutOptions.Center
                    };
                    var checkLabel = new Label
                    {
                        Text = "✓", FontSize = 14, FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
                        IsVisible = isPurchased
                    };
                    checkbox.Content = checkLabel;

                    var priceLabel = new Label
                    {
                        Text = $"{item.Price * item.TotalQuantity:F2} €",
                        FontSize = 14, FontAttributes = FontAttributes.Bold,
                        TextColor = isPurchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary"),
                        HorizontalOptions = LayoutOptions.End
                    };

                    var rightStack = new VerticalStackLayout
                    {
                        Spacing = 4,
                        HorizontalOptions = LayoutOptions.End,
                        VerticalOptions = LayoutOptions.Center
                    };
                    rightStack.Children.Add(priceLabel);
                    rightStack.Children.Add(checkbox);

                    Grid.SetColumn(midStack, 1);
                    Grid.SetColumn(rightStack, 2);
                    itemGrid.Children.Add(img);
                    itemGrid.Children.Add(midStack);
                    itemGrid.Children.Add(rightStack);

                    // Tap checkbox to toggle purchased
                    var key = purchaseKey;
                    var checkboxTap = new TapGestureRecognizer();
                    checkboxTap.Tapped += (s, e) =>
                    {
                        if (_familyPurchasedItems.Contains(key))
                            _familyPurchasedItems.Remove(key);
                        else
                            _familyPurchasedItems.Add(key);
                        var purchased = _familyPurchasedItems.Contains(key);
                        checkbox.BackgroundColor = purchased ? Color.FromArgb("#E63946") : Colors.Transparent;
                        checkLabel.IsVisible = purchased;
                        nameLabel.TextDecorations = purchased ? TextDecorations.Strikethrough : TextDecorations.None;
                        nameLabel.TextColor = purchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary");
                        priceLabel.TextColor = purchased ? GetAppColor("AppTextHint") : GetAppColor("AppTextPrimary");
                        itemGrid.Opacity = purchased ? 0.5 : 1.0;
                    };
                    checkbox.GestureRecognizers.Add(checkboxTap);

                    storeLayout.Children.Add(itemGrid);
                    storeLayout.Children.Add(new BoxView { Color = GetAppColor("AppBorder"), HeightRequest = 1 });
                }

                storeCard.Content = storeLayout;
                StoresContainer.Children.Add(storeCard);
            }
        }

        // ── Mode (Najjeftinije / Manje radnji) ───────────────────────────────

        private void OnModeChanged(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            _mode = btn.CommandParameter?.ToString() ?? "cheapest";

            BtnCheapest.BackgroundColor = _mode == "cheapest"
                ? Color.FromArgb("#E63946") : GetAppColor("AppBorder");
            BtnCheapest.TextColor = _mode == "cheapest"
                ? Colors.White : GetAppColor("AppTextPrimary");
            BtnMinStores.BackgroundColor = _mode == "minstores"
                ? Color.FromArgb("#E63946") : GetAppColor("AppBorder");
            BtnMinStores.TextColor = _mode == "minstores"
                ? Colors.White : GetAppColor("AppTextPrimary");

            if (_isFamily && _familyResult != null)
                ShowFamilyResult(_familyResult);
            else if (!_isFamily && _personalResult != null)
                ShowPersonalResult();
        }

        private async Task ShowProductImageFullscreen(int productId)
        {
            if (_isShowingImage) return;
            _isShowingImage = true;
            try
            {
                var page = new ContentPage { BackgroundColor = Colors.Black };
                var imgGrid = new Grid { BackgroundColor = Colors.Black };
                imgGrid.Children.Add(new Image
                {
                    Source = new UriImageSource
                    {
                        Uri = new Uri($"https://api.napopustu.me/api/product/{productId}/photo"),
                        CacheValidity = TimeSpan.FromDays(7)
                    },
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                });
                var closeBtn = new Button
                {
                    Text = "✕", FontSize = 18,
                    BackgroundColor = Color.FromArgb("#99000000"),
                    TextColor = Colors.White,
                    CornerRadius = 20, WidthRequest = 40, HeightRequest = 40,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Start,
                    Margin = new Thickness(0, 44, 16, 0)
                };

                bool dismissed = false;
                async Task DismissAsync()
                {
                    if (dismissed) return;
                    dismissed = true;
                    _isShowingImage = false;
                    await Navigation.PopModalAsync(false);
                }

                closeBtn.Clicked += async (s, e) => await DismissAsync();
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (s, e) => await DismissAsync();
                imgGrid.GestureRecognizers.Add(tap);
                imgGrid.Children.Add(closeBtn);
                page.Content = imgGrid;
                await Navigation.PushModalAsync(page, false);
            }
            catch
            {
                _isShowingImage = false;
            }
        }

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }
    }
}
