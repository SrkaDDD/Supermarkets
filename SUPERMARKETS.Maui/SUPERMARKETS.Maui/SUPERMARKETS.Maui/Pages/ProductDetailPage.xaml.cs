using SUPERMARKETS.Maui.Converters;
using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    [QueryProperty(nameof(ProductId), "id")]
    public partial class ProductDetailPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly ShoppingCartService _cart;
        private readonly FamilyCartService _familyCart;

        private int _productId;
        private ProductDetail? _product;
        private decimal _cartQuantity;
        private bool _isFavorite;
        private List<SimilarProductItem> _similarProducts = new();

        public int ProductId
        {
            get => _productId;
            set
            {
                _productId = value;
                _ = LoadProductAsync();
            }
        }

        public ProductDetailPage(ApiService api, ShoppingCartService cart, FamilyCartService familyCart)
        {
            InitializeComponent();
            _api = api;
            _cart = cart;
            _familyCart = familyCart;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (_product != null)
            {
                var cartItem = _cart.Items.FirstOrDefault(c => c.ProductId == _productId);
                _cartQuantity = cartItem?.Quantity ?? 0;
                UpdateCartDisplay();
            }

            var token = await SecureStorage.GetAsync("jwt_token");
            var isLoggedIn = !string.IsNullOrEmpty(token);

            FridgeBtn.IsVisible = isLoggedIn;

            if (isLoggedIn && _productId > 0)
            {
                _api.SetToken(token!);
                var ids = await _api.GetFavoriteIdsAsync();
                _isFavorite = ids.Contains(_productId);
                FavoriteLabel.Text = _isFavorite ? "🧡" : "🤍";
            }
        }

        private async Task LoadProductAsync()
        {
            if (_productId <= 0) return;

            await MainThread.InvokeOnMainThreadAsync(() =>
                LoadingOverlay.IsVisible = true);

            var detailTask = _api.GetProductDetailAsync(_productId);
            var similarTask = _api.GetSimilarProductsAsync(_productId);
            await Task.WhenAll(detailTask, similarTask);
            _product = detailTask.Result;
            _similarProducts = similarTask.Result;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                LoadingOverlay.IsVisible = false;

                if (_product == null)
                {
                    await DisplayAlert("Greška", "Nije moguće učitati proizvod.", "OK");
                    return;
                }

                BuildUI();
                if (_similarProducts.Count > 0)
                    BuildSimilarProducts();
            });
        }

        private void BuildUI()
        {
            if (_product == null) return;

            // Cijene po prodavnicama — odmah vidljivo, pa punimo
            PricesSectionContainer.IsVisible = _product.Prices.Count > 0;
            if (_product.Prices.Count > 0)
            {
                try { BuildPriceRows(); }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"BuildPriceRows error: {ex}");
                }
            }

            // Slika
            ProductImage.Source = new UriImageSource
            {
                Uri = new Uri($"https://api.napopustu.me/api/product/{_productId}/photo"),
                CachingEnabled = true,
                CacheValidity = TimeSpan.FromDays(7)
            };

            // Naziv
            ProductName.Text = _product.Name ?? "";

            // Info redovi s emoji ikonama
            if (!string.IsNullOrEmpty(_product.Category))
            {
                CategoryRow.Text = $"📂  {_product.Category}";
                CategoryRow.IsVisible = true;
            }
            if (!string.IsNullOrEmpty(_product.Manufacturer))
            {
                ManufacturerRow.Text = $"🏭  {_product.Manufacturer}";
                ManufacturerRow.IsVisible = true;
            }
            if (_product.Weight.HasValue)
            {
                WeightRow.Text = $"⚖️  {_product.Weight} {_product.WeightType}";
                WeightRow.IsVisible = true;
            }

            // Opis
            if (!string.IsNullOrEmpty(_product.Description))
            {
                DescriptionLabel.Text = _product.Description;
                DescriptionLabel.IsVisible = true;
            }

            // Najniža cijena
            var lowest = _product.Prices.FirstOrDefault();
            if (lowest != null)
            {
                LowestPriceLabel.Text = $"{lowest.Price:F2} €";

                if (lowest.RegularPrice.HasValue && lowest.RegularPrice > lowest.Price)
                {
                    RegularPriceLabel.Text = $"{lowest.RegularPrice:F2} €";
                    RegularPriceBorder.IsVisible = true;

                    var pct = (int)Math.Round((1 - lowest.Price / lowest.RegularPrice.Value) * 100);
                    DiscountLabel.Text = $"-{pct}%";
                    DiscountBadge.IsVisible = true;
                }

                // Cijena po kg/l
                if (_product.Weight.HasValue && _product.Weight > 0)
                {
                    string? ppu = _product.WeightType switch
                    {
                        "g"  => $"{lowest.Price * 1000 / _product.Weight.Value:F2} €/kg",
                        "ml" => $"{lowest.Price * 1000 / _product.Weight.Value:F2} €/l",
                        _    => null
                    };
                    if (ppu != null)
                    {
                        PricePerUnitLabel.Text = ppu;
                        PricePerUnitBorder.IsVisible = true;
                    }
                }
            }
            else
            {
                LowestPriceLabel.Text = "N/A";
            }

            // Korpa
            var cartItem = _cart.Items.FirstOrDefault(c => c.ProductId == _productId);
            _cartQuantity = cartItem?.Quantity ?? 0;
            UpdateCartDisplay();

            // Cijene po prodavnicama
            if (_product.Prices.Count > 0)
            {
                BuildPriceRows();
                PricesSectionContainer.IsVisible = true;
            }
        }

        private void BuildPriceRows()
        {
            PricesContainer.Children.Clear();

            var converter    = new SellerLogoConverter();
            var borderColor  = GetAppColor("AppBorder");
            var textPrimary  = GetAppColor("AppTextPrimary");
            var textHint     = GetAppColor("AppTextHint");
            var cheapestGreen = Color.FromArgb("#1A4CAF50");

            for (int i = 0; i < _product!.Prices.Count; i++)
            {
                var price = _product.Prices[i];
                bool isCheapest = i == 0;
                bool hasDiscount = price.RegularPrice.HasValue && price.RegularPrice > price.Price;
                int pct = hasDiscount
                    ? (int)Math.Round((1 - price.Price / price.RegularPrice!.Value) * 100)
                    : 0;

                // Red: logo+naziv(*) | cijena(72) | redovna(56) | popust(44)
                var row = new Grid
                {
                    BackgroundColor = isCheapest ? cheapestGreen : Colors.Transparent,
                    Padding = new Thickness(12, 10, 12, 10),
                    ColumnSpacing = 6
                };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });

                // -- Kolona 0: Logo + naziv + "najjeftinija" badge
                var nameStack = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };

                var iconName = converter.Convert(price.SellerId, typeof(ImageSource), null,
                    System.Globalization.CultureInfo.CurrentCulture) as string ?? "placeholder.png";
                nameStack.Children.Add(new Image
                {
                    WidthRequest = 26,
                    HeightRequest = 26,
                    Aspect = Aspect.AspectFit,
                    Source = ImageSource.FromFile(iconName),
                    VerticalOptions = LayoutOptions.Center
                });

                var innerName = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                innerName.Children.Add(new Label
                {
                    Text = price.SellerName ?? $"Prodavnica {price.SellerId}",
                    FontSize = 13,
                    TextColor = textPrimary,
                    FontAttributes = isCheapest ? FontAttributes.Bold : FontAttributes.None
                });
                if (isCheapest)
                {
                    var badge = new Border
                    {
                        BackgroundColor = Color.FromArgb("#1A198754"),
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
                        Stroke = Colors.Transparent,
                        Padding = new Thickness(5, 1)
                    };
                    badge.Content = new Label
                    {
                        Text = "najjeftinija",
                        FontSize = 10,
                        TextColor = Color.FromArgb("#198754"),
                        FontAttributes = FontAttributes.Bold
                    };
                    innerName.Children.Add(badge);
                }
                nameStack.Children.Add(innerName);
                Grid.SetColumn(nameStack, 0);
                row.Children.Add(nameStack);

                // -- Kolona 1: Cijena (crvena, bold)
                var priceLabel = new Label
                {
                    Text = $"{price.Price:F2} €",
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#E63946"),
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(priceLabel, 1);
                row.Children.Add(priceLabel);

                // -- Kolona 2: Redovna cijena (precrtan) ili prazno
                if (hasDiscount)
                {
                    var regular = new Label
                    {
                        Text = $"{price.RegularPrice:F2} €",
                        FontSize = 11,
                        TextDecorations = TextDecorations.Strikethrough,
                        TextColor = textHint,
                        HorizontalOptions = LayoutOptions.End,
                        VerticalOptions = LayoutOptions.Center
                    };
                    Grid.SetColumn(regular, 2);
                    row.Children.Add(regular);
                }

                // -- Kolona 3: Popust badge (-X%) ili prazno
                if (hasDiscount)
                {
                    var pctBadge = new Border
                    {
                        BackgroundColor = Color.FromArgb("#1AE63946"),
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
                        Stroke = Colors.Transparent,
                        Padding = new Thickness(4, 2),
                        HorizontalOptions = LayoutOptions.End,
                        VerticalOptions = LayoutOptions.Center
                    };
                    pctBadge.Content = new Label
                    {
                        Text = $"-{pct}%",
                        FontSize = 10,
                        TextColor = Color.FromArgb("#E63946"),
                        FontAttributes = FontAttributes.Bold
                    };
                    Grid.SetColumn(pctBadge, 3);
                    row.Children.Add(pctBadge);
                }

                PricesContainer.Children.Add(row);

                // Separator (ne iza zadnjeg)
                if (i < _product.Prices.Count - 1)
                {
                    PricesContainer.Children.Add(new BoxView
                    {
                        HeightRequest = 1,
                        BackgroundColor = borderColor
                    });
                }
            }
        }

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }

        private void UpdateCartDisplay()
        {
            var naMjeru = _product?.NaMjeru ?? false;
            CartQuantityLabel.Text = naMjeru
                ? (_cartQuantity > 0 ? $"{_cartQuantity:0.0} kg" : "0.0 kg")
                : (_cartQuantity > 0 ? ((int)_cartQuantity).ToString() : "0");
        }

        private void BuildSimilarProducts()
        {
            SimilarContainer.Children.Clear();
            var textPrimary = GetAppColor("AppTextPrimary");
            var textHint    = GetAppColor("AppTextHint");
            var surface     = GetAppColor("AppSurface");
            var border      = GetAppColor("AppBorder");

            foreach (var item in _similarProducts)
            {
                var card = new Border
                {
                    BackgroundColor = surface,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Stroke = border,
                    StrokeThickness = 1,
                    WidthRequest = 130,
                    Padding = new Thickness(8),
                    Margin = new Thickness(0, 0, 8, 0)
                };

                var stack = new VerticalStackLayout { Spacing = 4 };

                stack.Children.Add(new FFImageLoading.Maui.CachedImage
                {
                    HeightRequest = 90,
                    WidthRequest = 114,
                    Aspect = Aspect.AspectFit,
                    LoadingPlaceholder = "placeholder.png",
                    ErrorPlaceholder = "placeholder.png",
                    CacheDuration = TimeSpan.FromDays(7),
                    Source = $"https://api.napopustu.me/api/product/{item.Id}/photo"
                });

                stack.Children.Add(new Label
                {
                    Text = item.Name ?? "",
                    FontSize = 11,
                    TextColor = textPrimary,
                    MaxLines = 2,
                    LineBreakMode = LineBreakMode.TailTruncation
                });

                if (item.Price.HasValue)
                {
                    var priceRow = new HorizontalStackLayout { Spacing = 4 };
                    priceRow.Children.Add(new Label
                    {
                        Text = $"{item.Price:F2} €",
                        FontSize = 12,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#E63946"),
                        VerticalOptions = LayoutOptions.Center
                    });
                    if (item.RegularPrice.HasValue && item.RegularPrice > item.Price)
                    {
                        priceRow.Children.Add(new Label
                        {
                            Text = $"{item.RegularPrice:F2} €",
                            FontSize = 10,
                            TextDecorations = TextDecorations.Strikethrough,
                            TextColor = textHint,
                            VerticalOptions = LayoutOptions.Center
                        });
                    }
                    stack.Children.Add(priceRow);
                }

                card.Content = stack;

                var tap = new TapGestureRecognizer();
                var itemId = item.Id;
                tap.Tapped += async (s, e) =>
                    await Shell.Current.GoToAsync($"productdetail?id={itemId}");
                card.GestureRecognizers.Add(tap);

                SimilarContainer.Children.Add(card);
            }

            SimilarSectionContainer.IsVisible = true;
        }

        private void OnAddToCartClicked(object sender, EventArgs e)
        {
            if (_product == null) return;

            var vm = new ProductItemViewModel(new ProductItem
            {
                Id = _product.Id,
                Name = _product.Name,
                Photo = _product.Photos.FirstOrDefault(ph => ph.Featured)?.Name
                        ?? _product.Photos.FirstOrDefault()?.Name,
                Price = _product.Prices.FirstOrDefault()?.Price,
                RegularPrice = _product.Prices.FirstOrDefault()?.RegularPrice,
                NaMjeru = _product.NaMjeru
            });

            _cart.Add(vm);

            var addStep = _product.NaMjeru ? 0.1m : 1m;
            _cartQuantity = Math.Round(_cartQuantity + addStep, 3);
            UpdateCartDisplay();
        }

        private void OnRemoveOneClicked(object sender, EventArgs e)
        {
            if (_product == null || _cartQuantity <= 0) return;

            var remStep = _product.NaMjeru ? 0.1m : 1m;
            var newQty = Math.Round(_cartQuantity - remStep, 3);
            if (newQty <= 0)
            {
                _cartQuantity = 0;
                _cart.Remove(_productId);
            }
            else
            {
                _cartQuantity = newQty;
                _cart.DecreaseQuantity(_productId);
            }
            UpdateCartDisplay();
        }

        private async void OnFavoriteTapped(object sender, TappedEventArgs e)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna",
                    "Prijavite se da biste koristili omiljene proizvode.", "OK");
                return;
            }
            _api.SetToken(token);

            var result = await _api.ToggleFavoriteAsync(_productId);
            if (result == null) return;

            _isFavorite = result.Value;
            FavoriteLabel.Text = _isFavorite ? "🧡" : "🤍";
        }

        private async void OnAddToFamilyCartClicked(object sender, EventArgs e)
        {
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna",
                    "Moraš biti prijavljen da koristiš familijsku korpu.", "OK");
                return;
            }

            if (!_familyCart.IsInFamily)
            {
                bool go = await DisplayAlert("Nisi u grupi",
                    "Nisi član familijske grupe. Idi na stranicu Familija da napraviš ili se pridružiš grupi?",
                    "Da", "Odustani");
                if (go) await Shell.Current.GoToAsync("//family");
                return;
            }

            if (_product == null) return;

            var btn = (Button)sender;
            btn.IsEnabled = false;

            var photo = _product.Photos.FirstOrDefault(ph => ph.Featured)?.Name
                        ?? _product.Photos.FirstOrDefault()?.Name;
            var price = _product.Prices.FirstOrDefault()?.Price ?? 0;
            var success = await _familyCart.AddAsync(_productId, _product.Name ?? "", price, photo);

            if (success)
            {
                var orig = btn.Text;
                btn.Text = "✓ Dodano";
                btn.TextColor = Color.FromArgb("#4caf50");
                await Task.Delay(900);
                btn.Text = orig;
                btn.TextColor = GetAppColor("AppTextSecondary");
            }
            else
            {
                await DisplayAlert("Greška", "Nije moguće dodati u zajedničku korpu.", "OK");
            }

            btn.IsEnabled = true;
        }

        private async void OnAddToFridgeClicked(object sender, EventArgs e)
        {
            if (_product == null) return;

            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna",
                    "Moraš biti prijavljen da koristiš frižider.", "OK");
                return;
            }
            _api.SetToken(token);

            var btn = (Button)sender;
            btn.IsEnabled = false;

            try
            {
                await _api.AddFridgeByProductIdAsync(_productId, 1);
                var orig = btn.Text;
                btn.Text = "✓ Dodano";
                btn.TextColor = Color.FromArgb("#4caf50");
                await Task.Delay(900);
                btn.Text = orig;
                btn.TextColor = GetAppColor("AppTextSecondary");
            }
            catch
            {
                await DisplayAlert("Greška", "Nije moguće dodati u frižider.", "OK");
            }

            btn.IsEnabled = true;
        }

        private async void OnBackTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("..");

        protected override bool OnBackButtonPressed()
        {
            _ = Shell.Current.GoToAsync("..");
            return true;
        }
    }
}
