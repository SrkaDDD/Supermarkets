using SUPERMARKETS.Maui.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ProductsPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly ShoppingCartService _cart;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading = false;
        private bool _isLoadingMore = false;
        private string _currentFilter = "all";
        private string _searchQuery = "";
        private int? _selectedCategoryId = null;
        private string _selectedCategoryName = "";
        private string _breadcrumbPath = "";
        private ObservableCollection<ProductItemViewModel> _products = new();
        private List<Category> _categories = new();

        private int? _minDiscount = null;
        private int? _maxDiscount = null;

        private double _cartX = 0;
        private double _cartY = 0;
        private double _dragStartX = 0;
        private double _dragStartY = 0;

        private double _lastScrollY = 0;
        private bool _isHeaderCollapsed = false;

        private readonly FamilyCartService _familyCart;
        private readonly ProductPreloadService _preload;
        private HashSet<int> _favoriteIds = new();

        public ProductsPage(ApiService api, ShoppingCartService cart,
                          FamilyCartService familyCart, ProductPreloadService preload)
        {
            InitializeComponent();
            _api = api;
            _cart = cart;
            _familyCart = familyCart;
            _preload = preload;
            _cart.CartChanged += UpdateCartUI;
        }

        private bool _initialLoadDone = false;

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            UpdateCartUI();
            var token = await SecureStorage.GetAsync("jwt_token");
            if (!string.IsNullOrEmpty(token))
            {
                _api.SetToken(token);
                _ = _familyCart.RefreshAsync();
            }
            if (_categories.Count == 0)
                await LoadCategories();

            // Učitaj samo jednom pri prvom pojavljivanju
            // ili ako je lista prazna (npr. nakon greške)
            if (!_initialLoadDone || _products.Count == 0)
            {
                _initialLoadDone = true;
                await LoadProducts(1);
            }

            // Učitaj omiljene (samo za prijavljene korisnike)
            if (!string.IsNullOrEmpty(token))
                _ = LoadFavoritesAsync();
        }

        private async Task LoadFavoritesAsync()
        {
            var ids = await _api.GetFavoriteIdsAsync();
            _favoriteIds = new HashSet<int>(ids);
            foreach (var p in _products)
                p.IsFavorite = _favoriteIds.Contains(p.Id);

            var favItems = await _api.GetFavoritesAsync();
            UpdateFavBanner(favItems);
        }

        private void UpdateFavBanner(List<ProductItem> favItems)
        {
            var favProducts = favItems.Take(10).ToList();
            MainThread.BeginInvokeOnMainThread(() =>
            {
                FavBannerItems.Children.Clear();
                if (!favProducts.Any())
                {
                    FavBanner.IsVisible = false;
                    return;
                }
                foreach (var p in favProducts)
                {
                    var item = new VerticalStackLayout
                    {
                        WidthRequest = 70,
                        Spacing = 3
                    };
                    // Tap na omiljeni proizvod u baneru — otvori detalj stranicu
                    var tapItem = p; // closure
                    var tapGesture = new TapGestureRecognizer();
                    tapGesture.Tapped += async (s, e) =>
                    {
                        await Shell.Current.GoToAsync($"productdetail?id={tapItem.Id}");
                    };
                    item.GestureRecognizers.Add(tapGesture);
                    var img = new FFImageLoading.Maui.CachedImage
                    {
                        HeightRequest = 60,
                        WidthRequest = 60,
                        Aspect = Aspect.AspectFit,
                        Source = new UriImageSource { Uri = new Uri($"https://api.napopustu.me/api/product/{p.Id}/photo") }
                    };
                    var lbl = new Label
                    {
                        Text = p.Name,
                        FontSize = 10,
                        MaxLines = 2,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        TextColor = (Color)Application.Current!.Resources["AppTextPrimary"]
                    };
                    item.Children.Add(img);
                    item.Children.Add(lbl);
                    FavBannerItems.Children.Add(item);
                }
                FavBanner.IsVisible = true;
            });
        }

        private async void OnFavBannerViewAllTapped(object sender, TappedEventArgs e)
            => await Shell.Current.GoToAsync("//favorites");

        private async void OnProductCardTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is ProductItemViewModel vm)
                await Shell.Current.GoToAsync($"productdetail?id={vm.Id}");
        }

        private async void OnFavoriteTapped(object sender, TappedEventArgs e)
        {
            var vm = e.Parameter as ProductItemViewModel;
            if (vm == null) return;

            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna", "Prijavite se da biste koristili omiljene proizvode.", "OK");
                return;
            }
            _api.SetToken(token);

            var result = await _api.ToggleFavoriteAsync(vm.Id);
            if (result == null) return;
            vm.IsFavorite = result.Value;
            if (result.Value) _favoriteIds.Add(vm.Id);
            else _favoriteIds.Remove(vm.Id);
            _ = LoadFavoritesAsync();
        }



        private async void OnDiscountFilterTapped(object sender, TappedEventArgs e)
        {
            var options = new[]
            {
                "Svi popusti",
                "1% - 10%",
                "10% - 20%",
                "20% - 30%",
                "30% - 40%",
                "40% - 50%",
                "50%+"
            };

            var result = await DisplayActionSheet(
                "Filter po popustu", "Odustani", null, options);

            if (result == null || result == "Odustani") return;

            switch (result)
            {
                case "Svi popusti":
                    _minDiscount = null; _maxDiscount = null;
                    DiscountFilterLabel.Text = "% Popust";
                    DiscountFilterBtn.BackgroundColor = GetAppColor("AppBorder");
                    DiscountFilterBtn.Stroke = GetAppColor("AppBorder");
                    break;
                case "1% - 10%":
                    _minDiscount = 1; _maxDiscount = 10;
                    DiscountFilterLabel.Text = "1% - 10%";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
                case "10% - 20%":
                    _minDiscount = 10; _maxDiscount = 20;
                    DiscountFilterLabel.Text = "10% - 20%";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
                case "20% - 30%":
                    _minDiscount = 20; _maxDiscount = 30;
                    DiscountFilterLabel.Text = "20% - 30%";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
                case "30% - 40%":
                    _minDiscount = 30; _maxDiscount = 40;
                    DiscountFilterLabel.Text = "30% - 40%";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
                case "40% - 50%":
                    _minDiscount = 40; _maxDiscount = 50;
                    DiscountFilterLabel.Text = "40% - 50%";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
                case "50%+":
                    _minDiscount = 50; _maxDiscount = null;
                    DiscountFilterLabel.Text = "50%+";
                    DiscountFilterBtn.BackgroundColor = Color.FromArgb("#E63946");
                    DiscountFilterBtn.Stroke = Color.FromArgb("#E63946");
                    DiscountFilterLabel.TextColor = Colors.White;
                    break;
            }

            // Reset TextColor kad je "Svi popusti"
            if (_minDiscount == null)
                DiscountFilterLabel.TextColor = GetAppColor("AppTextPrimary");

            await LoadProducts(1);
        }





        // ── Helper za boje teme ───────────────────────────────────

        private Color GetAppColor(string key)
        {
            if (Application.Current?.Resources.TryGetValue(key, out var val) == true && val is Color c)
                return c;
            return Colors.Gray;
        }

        // ── Korpa ─────────────────────────────────────────────────

        private void UpdateCartUI()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var items = _cart.Items;
                var count = items.Sum(i => i.NaMjeru ? 1 : (int)i.Quantity);
                var total = items.Sum(i => (i.Price ?? 0) * i.Quantity);
                CartCountLabel.Text = count.ToString();
                CartTotalLabel.Text = $"{total:F2} €";
            });
        }

        private async void OnCartTapped(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("//shoppinglist");
        }

        private void OnCartPanned(object sender, PanUpdatedEventArgs e)
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    _dragStartX = FloatingCart.TranslationX;
                    _dragStartY = FloatingCart.TranslationY;
                    break;
                case GestureStatus.Running:
                    FloatingCart.TranslationX = _dragStartX + e.TotalX;
                    FloatingCart.TranslationY = _dragStartY + e.TotalY;
                    break;
                case GestureStatus.Completed:
                    _cartX = FloatingCart.TranslationX;
                    _cartY = FloatingCart.TranslationY;
                    break;
            }
        }

        private void OnCollectionScrolled(object sender, ItemsViewScrolledEventArgs e)
        {
            var scrollY = e.VerticalOffset;
            var scrollingDown = scrollY > _lastScrollY + 10;

            if (!scrollingDown) 
            {
                _lastScrollY = scrollY;
                return;
            }

            _lastScrollY = scrollY;

            if (!_isHeaderCollapsed && scrollY > 60)
            {
                _isHeaderCollapsed = true;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    FilterBar.IsVisible = false;
                    FilterBar.Opacity = 1;
                    FilterToggleArrow.Text = "▼";
                });
            }
        }

        private async void OnFilterToggleTapped(object sender, TappedEventArgs e)
        {
            if (_isHeaderCollapsed)
            {
                _isHeaderCollapsed = false;
                FilterBar.IsVisible = true;
                FilterBar.Opacity = 0;
                await FilterBar.FadeTo(1, 200);
                FilterToggleArrow.Text = "▲";
            }
            else
            {
                _isHeaderCollapsed = true;
                await FilterBar.FadeTo(0, 150);
                FilterBar.IsVisible = false;
                FilterToggleArrow.Text = "▼";
            }
        }

        // ── Kategorije ────────────────────────────────────────────

        private async Task LoadCategories()
        {
            var cats = await _api.GetCategoriesAsync();
            if (cats == null) return;
            _categories = cats;
            BuildCategoriesPanel();
        }

        private void BuildCategoriesPanel()
        {
            CategoriesPanel.Children.Clear();
            CategoriesPanel.Children.Add(MakeRow("🏠  Sve kategorije", null, 0, "Sve kategorije"));

            foreach (var parent in _categories)
            {
                var childContainer = new VerticalStackLayout { IsVisible = false };

                foreach (var child in parent.Children)
                {
                    var grandContainer = new VerticalStackLayout { IsVisible = false };
                    foreach (var grand in child.Children)
                    {
                        var breadcrumb = $"{parent.Name} › {child.Name} › {grand.Name}";
                        grandContainer.Children.Add(MakeRow(grand.Name, grand.Id, 2, breadcrumb));
                    }

                    var childBreadcrumb = $"{parent.Name} › {child.Name}";
                    var childWrapper = new VerticalStackLayout();
                    childWrapper.Children.Add(
                        MakeRowWithExpand(child.Name, child.Id, 1, childBreadcrumb, grandContainer));
                    if (child.Children.Count > 0)
                        childWrapper.Children.Add(grandContainer);

                    childContainer.Children.Add(childWrapper);
                }

                var parentWrapper = new VerticalStackLayout();
                parentWrapper.Children.Add(
                    MakeRowWithExpand(parent.Name, parent.Id, 0, parent.Name, childContainer));
                if (parent.Children.Count > 0)
                    parentWrapper.Children.Add(childContainer);

                CategoriesPanel.Children.Add(parentWrapper);
            }
        }

        private View MakeRow(string text, int? categoryId, int level, string breadcrumb)
        {
            var leftPad = 16 + level * 20;
            var bg = level == 0 ? GetAppColor("AppSurface") :
                     level == 1 ? GetAppColor("AppBackground") :
                                  GetAppColor("AppBackground");

            var grid = new Grid
            {
                Padding = new Thickness(leftPad, 14, 16, 14),
                BackgroundColor = bg,
                MinimumHeightRequest = 48
            };

            var label = new Label
            {
                Text = text,
                FontSize = level == 0 ? 15 : level == 1 ? 14 : 13,
                TextColor = GetAppColor("AppTextPrimary"),
                VerticalOptions = LayoutOptions.Center
            };
            grid.Children.Add(label);

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) =>
            {
                if (categoryId.HasValue)
                    SelectCategory(categoryId.Value, breadcrumb);
                else
                    ClearCategory();
                CategoriesOverlay.IsVisible = false;
                await LoadProducts(1);
            };
            grid.GestureRecognizers.Add(tap);

            var wrapper = new VerticalStackLayout();
            wrapper.Children.Add(grid);
            wrapper.Children.Add(new BoxView
            {
                HeightRequest = 1,
                BackgroundColor = GetAppColor("AppBorder")
            });
            return wrapper;
        }

        private View MakeRowWithExpand(string text, int? categoryId,
            int level, string breadcrumb, VerticalStackLayout childContainer)
        {
            var leftPad = 16 + level * 20;
            var bg = level == 0 ? GetAppColor("AppSurface") :
                     level == 1 ? GetAppColor("AppBackground") :
                                  GetAppColor("AppBackground");

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = new GridLength(52) }
                },
                BackgroundColor = bg,
                MinimumHeightRequest = 48
            };

            var labelBg = new Grid
            {
                Padding = new Thickness(leftPad, 14, 8, 14)
            };
            var label = new Label
            {
                Text = text,
                FontSize = level == 0 ? 15 : 14,
                FontAttributes = level == 0 ? FontAttributes.Bold : FontAttributes.None,
                TextColor = GetAppColor("AppTextPrimary"),
                VerticalOptions = LayoutOptions.Center
            };
            labelBg.Children.Add(label);
            Grid.SetColumn(labelBg, 0);
            grid.Children.Add(labelBg);

            var labelTap = new TapGestureRecognizer();
            labelTap.Tapped += async (s, e) =>
            {
                if (categoryId.HasValue)
                    SelectCategory(categoryId.Value, breadcrumb);
                else
                    ClearCategory();
                CategoriesOverlay.IsVisible = false;
                await LoadProducts(1);
            };
            labelBg.GestureRecognizers.Add(labelTap);

            var arrowBg = new Grid
            {
                BackgroundColor = GetAppColor("AppBorder"),
                MinimumWidthRequest = 52,
                MinimumHeightRequest = 48
            };
            var arrow = new Label
            {
                Text = "›",
                FontSize = 26,
                FontAttributes = FontAttributes.Bold,
                TextColor = GetAppColor("AppTextSecondary"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            arrowBg.Children.Add(arrow);
            Grid.SetColumn(arrowBg, 1);
            grid.Children.Add(arrowBg);

            var arrowTap = new TapGestureRecognizer();
            arrowTap.Tapped += (s, e) =>
            {
                childContainer.IsVisible = !childContainer.IsVisible;
                arrow.Text = childContainer.IsVisible ? "⌄" : "›";
            };
            arrowBg.GestureRecognizers.Add(arrowTap);

            var wrapper = new VerticalStackLayout();
            wrapper.Children.Add(grid);
            wrapper.Children.Add(new BoxView
            {
                HeightRequest = 1,
                BackgroundColor = GetAppColor("AppBorder")
            });
            return wrapper;
        }

        private void SelectCategory(int categoryId, string breadcrumb)
        {
            _selectedCategoryId = categoryId;
            _selectedCategoryName = breadcrumb;
            _currentFilter = "category";
            _searchQuery = "";
            SearchEntry.Text = "";

            FilterTabs.IsVisible = false;
            BreadcrumbBar.IsVisible = true;

            BreadcrumbItems.Children.Clear();
            var parts = breadcrumb.Split(" › ");

            for (int i = 0; i < parts.Length; i++)
            {
                var partName = parts[i];
                var isLast = i == parts.Length - 1;
                var partIndex = i;

                var partCategoryId = FindCategoryIdByPath(parts, partIndex);

                var lbl = new Label
                {
                    Text = partName,
                    FontSize = 14,
                    FontAttributes = isLast ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = isLast ? Color.FromArgb("#E63946") : GetAppColor("AppTextSecondary"),
                    VerticalOptions = LayoutOptions.Center,
                    Padding = new Thickness(4, 8)
                };

                if (!isLast && partCategoryId.HasValue)
                {
                    var catId = partCategoryId.Value;
                    var catBreadcrumb = string.Join(" › ", parts.Take(partIndex + 1));
                    var tap = new TapGestureRecognizer();
                    tap.Tapped += async (s, e) =>
                    {
                        SelectCategory(catId, catBreadcrumb);
                        await LoadProducts(1);
                    };
                    lbl.GestureRecognizers.Add(tap);
                    lbl.TextDecorations = TextDecorations.Underline;
                }

                BreadcrumbItems.Children.Add(lbl);

                if (!isLast)
                {
                    BreadcrumbItems.Children.Add(new Label
                    {
                        Text = " › ",
                        FontSize = 14,
                        TextColor = GetAppColor("AppTextHint"),
                        VerticalOptions = LayoutOptions.Center
                    });
                }
            }
        }

        private int? FindCategoryIdByPath(string[] parts, int depth)
        {
            if (depth == 0)
                return _categories.FirstOrDefault(c => c.Name == parts[0])?.Id;
            else if (depth == 1)
            {
                var parent = _categories.FirstOrDefault(c => c.Name == parts[0]);
                return parent?.Children.FirstOrDefault(c => c.Name == parts[1])?.Id;
            }
            else if (depth == 2)
            {
                var parent = _categories.FirstOrDefault(c => c.Name == parts[0]);
                var child = parent?.Children.FirstOrDefault(c => c.Name == parts[1]);
                return child?.Children.FirstOrDefault(c => c.Name == parts[2])?.Id;
            }
            return null;
        }

        private void ClearCategory()
        {
            _selectedCategoryId = null;
            _selectedCategoryName = "";
            _currentFilter = "all";

            FilterTabs.IsVisible = true;
            BreadcrumbBar.IsVisible = false;

            BtnSve.BackgroundColor = Color.FromArgb("#E63946");
            BtnSve.TextColor = Colors.White;
            BtnAkcije.BackgroundColor = GetAppColor("AppBorder");
            BtnAkcije.TextColor = GetAppColor("AppTextPrimary");
        }

        private async void OnClearCategory(object sender, EventArgs e)
        {
            ClearCategory();
            await LoadProducts(1);
        }

        private void OnCategoriesToggle(object sender, EventArgs e)
        {
            CategoriesOverlay.IsVisible = !CategoriesOverlay.IsVisible;
            FloatingCart.IsVisible = !CategoriesOverlay.IsVisible;
            FilterToggleRow.IsVisible = !CategoriesOverlay.IsVisible;
        }

        private void OnBackdropTapped(object sender, TappedEventArgs e)
        {
            CategoriesOverlay.IsVisible = false;
            FloatingCart.IsVisible = true;
            FilterToggleRow.IsVisible = true;
        }

        // ── Proizvodi ─────────────────────────────────────────────

        private async Task LoadProducts(int page)
        {
            if (_isLoading) return;
            _isLoading = true;

            bool hasCache = page == 1 && _currentFilter == "all" && _selectedCategoryId == null
                            && string.IsNullOrWhiteSpace(_searchQuery) && _minDiscount == null
                            && _preload.Page1 != null;

            if (page == 1 && !hasCache)
            {
                LoadingIndicator.IsVisible = true;
                LoadingIndicator.IsRunning = true;
            }

            try
            {
                ProductListResponse? response = null;

                // Koristi preloadovane podatke sa splash screena ako su dostupni
                if (page == 1 && _currentFilter == "all" && _selectedCategoryId == null
                    && string.IsNullOrWhiteSpace(_searchQuery) && _minDiscount == null
                    && _preload.Page1 != null)
                {
                    response = _preload.Page1;
                    _preload.Page1 = null;
                }
                else if (!string.IsNullOrWhiteSpace(_searchQuery))
                    response = await _api.SearchProductsAsync(_searchQuery, page);
                else if (_currentFilter == "discounts")
                    response = await _api.GetDiscountsAsync(page);
                else if (_currentFilter == "category" && _selectedCategoryId.HasValue)
                    response = await _api.GetProductsAsync(page,
                        categoryId: _selectedCategoryId,
                        minDiscount: _minDiscount,
                        maxDiscount: _maxDiscount);
                else
                    response = await _api.GetProductsAsync(page,
                        minDiscount: _minDiscount,
                        maxDiscount: _maxDiscount);

                if (response != null)
                {
                    _currentPage = page;
                    _totalPages = response.TotalPages;

                    var newItems = response.Data.Select(p => {
                        var vm = new ProductItemViewModel(p);
                        var cartItem = _cart.Items.FirstOrDefault(i => i.ProductId == p.Id);
                        if (cartItem != null)
                            vm.CartQuantity = cartItem.Quantity;
                        return vm;
                    }).ToList();

                    if (page == 1)
                    {
                        _isHeaderCollapsed = false;
                        _lastScrollY = 0;
                        FilterBar.IsVisible = true;
                        FilterBar.Opacity = 1;
                        FilterToggleArrow.Text = "▲";

                        _products = new ObservableCollection<ProductItemViewModel>(newItems);
                        ProductsCollection.ItemsSource = _products;
                        if (_products.Count > 0)
                            ProductsCollection.ScrollTo(_products[0], animate: false);
                    }
                    else
                    {
                        foreach (var item in newItems)
                            _products.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
            finally
            {
                _isLoading = false;
                _isLoadingMore = false;
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
                RefreshView.IsRefreshing = false;
            }
        }

        private async void OnLoadMore(object sender, EventArgs e)
        {
            if (_isLoadingMore || _isLoading) return;
            if (_currentPage >= _totalPages) return;

            _isLoadingMore = true;
            await LoadProducts(_currentPage + 1);
        }

        private async void OnSearchClicked(object sender, EventArgs e)
        {
            _searchQuery = SearchEntry.Text?.Trim() ?? "";
            _currentFilter = "";
            _selectedCategoryId = null;
            FilterTabs.IsVisible = true;
            BreadcrumbBar.IsVisible = false;
            await LoadProducts(1);
        }

        private void OnSearchCompleted(object sender, EventArgs e)
    => OnSearchClicked(sender, e);

        private async void OnFilterClicked(object sender, EventArgs e)
        {
            if (sender is Button btn)
            {
                _selectedCategoryId = null;
                _selectedCategoryName = "";
                _currentFilter = btn.CommandParameter?.ToString() ?? "all";
                _searchQuery = "";
                SearchEntry.Text = "";

                BtnSve.BackgroundColor = GetAppColor("AppBorder");
                BtnSve.TextColor = GetAppColor("AppTextPrimary");
                BtnAkcije.BackgroundColor = GetAppColor("AppBorder");
                BtnAkcije.TextColor = GetAppColor("AppTextPrimary");
                btn.BackgroundColor = Color.FromArgb("#E63946");
                btn.TextColor = Colors.White;

                FilterTabs.IsVisible = true;
                BreadcrumbBar.IsVisible = false;

                await LoadProducts(1);
            }
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            await LoadProducts(1);
        }

        private void OnAddToCartClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is ProductItemViewModel product)
            {
                _cart.Add(product);
                var addStep = product.NaMjeru ? 0.1m : 1m;
                product.CartQuantity = Math.Round(product.CartQuantity + addStep, 3);
            }
        }

        private void OnRemoveOneClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is ProductItemViewModel product)
            {
                if (product.CartQuantity <= 0) return;
                var remStep = product.NaMjeru ? 0.1m : 1m;
                var newQty = Math.Round(product.CartQuantity - remStep, 3);
                if (newQty <= 0)
                {
                    product.CartQuantity = 0;
                    _cart.Remove(product.Id);
                }
                else
                {
                    product.CartQuantity = newQty;
                    _cart.DecreaseQuantity(product.Id);
                }
            }
        }






        private async void OnAddToFamilyCartClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not ProductItemViewModel product)
                return;

            // Provjeri da li je ulogovan
            var token = await SecureStorage.GetAsync("jwt_token");
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Prijava potrebna",
                    "Moraš biti prijavljen da koristiš familijsku korpu.", "OK");
                await Shell.Current.GoToAsync("//login");
                return;
            }

            // Provjeri da li je u familijskoj grupi
            if (!_familyCart.IsInFamily)
            {
                bool goToFamily = await DisplayAlert("Nisi u grupi",
                    "Nisi član familijske grupe. Idi na stranicu Familija da napraviš ili se pridružiš grupi?",
                    "Da", "Odustani");
                if (goToFamily)
                    await Shell.Current.GoToAsync("//family");
                return;
            }

            // Animacija dugmeta da pokaže da radi
            var originalText = btn.Text;
            btn.IsEnabled = false;

            var success = await _familyCart.AddAsync(
                product.Id,
                product.Name ?? "",
                product.Price,
                product.Photo);

            if (success)
            {
                btn.Text = "✓";
                btn.TextColor = Color.FromArgb("#4caf50");
                await Task.Delay(900);
                btn.Text = originalText;
                btn.TextColor = GetAppColor("AppTextSecondary");
            }
            else
            {
                await DisplayAlert("Greška", "Nije moguće dodati u zajedničku korpu.", "OK");
            }

            btn.IsEnabled = true;
        }





    }

    public class ProductItemViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Photo { get; set; }
        public decimal? Price { get; set; }
        public decimal? RegularPrice { get; set; }
        public bool HasDiscount => RegularPrice.HasValue && RegularPrice > Price;

        public SellerPrice? Price1 => Prices.Count > 0 ? Prices[0] : null;
        public SellerPrice? Price2 => Prices.Count > 1 ? Prices[1] : null;
        public SellerPrice? Price3 => Prices.Count > 2 ? Prices[2] : null;
        public bool HasPrice2 => Price2 != null;
        public bool HasPrice3 => Price3 != null;

        public bool HasPrice1 => Price1 != null;
        public bool Price1HasDiscount => Price1 != null && Price1.RegularPrice.HasValue && Price1.RegularPrice > Price1.Price;
        public bool Price2HasDiscount => Price2 != null && Price2.RegularPrice.HasValue && Price2.RegularPrice > Price2.Price;
        public bool Price3HasDiscount => Price3 != null && Price3.RegularPrice.HasValue && Price3.RegularPrice > Price3.Price;

        public decimal? Weight { get; set; }
        public string? WeightType { get; set; }
        public string? TypeOfPackaging { get; set; }
        public int? NumberInPackaging { get; set; }
        public List<SellerPrice> Prices { get; set; } = new();
        public bool NaMjeru { get; set; }
        public bool IsAgeRestricted { get; set; }
        public bool IsBlocked => IsAgeRestricted && !AppState.IsAdult;

        // Cijena po kg/l
        public string PricePerUnit
        {
            get
            {
                if (Price == null || Weight == null || Weight == 0) return "";
                if (WeightType == "g")
                    return $"{(Price * 1000 / Weight):F2} €/kg";
                if (WeightType == "ml")
                    return $"{(Price * 1000 / Weight):F2} €/l";
                return "";
            }
        }


        public int? DiscountPercent
        {
            get
            {
                if (!HasDiscount || Price == null || RegularPrice == null || RegularPrice == 0)
                    return 0;
                return (int)Math.Round((1 - (Price.Value / RegularPrice.Value)) * 100);
            }
        }

        // Cijena po komadu
        public string PricePerPiece
        {
            get
            {
                if (Price == null || NumberInPackaging == null || NumberInPackaging <= 1) return "";
                var perPiece = Price.Value / NumberInPackaging.Value;
                return $"{perPiece:F3} €/kom";
            }
        }

        private bool _isFavorite = false;
        public bool IsFavorite
        {
            get => _isFavorite;
            set
            {
                _isFavorite = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFavorite)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FavoriteIcon)));
            }
        }
        public string FavoriteIcon => _isFavorite ? "🧡" : "🤍";

        private decimal _cartQuantity = 0;
        public decimal CartQuantity
        {
            get => _cartQuantity;
            set
            {
                _cartQuantity = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantity)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantityDisplay)));
            }
        }

        public string CartQuantityDisplay => NaMjeru
            ? (_cartQuantity > 0 ? $"{_cartQuantity:0.0} kg" : "0.0 kg")
            : (_cartQuantity > 0 ? ((int)_cartQuantity).ToString() : "0");

        public ProductItemViewModel(ProductItem p)
        {
            Id = p.Id;
            Name = p.Name;
            Photo = p.Photo;
            Price = p.Price;
            RegularPrice = p.RegularPrice;
            Weight = p.Weight;
            WeightType = p.WeightType;
            TypeOfPackaging = p.TypeOfPackaging;
            NumberInPackaging = p.NumberInPackaging;
            Prices = p.Prices;
            NaMjeru = p.NaMjeru;
            IsAgeRestricted = p.IsAgeRestricted;
        }
    }
}
