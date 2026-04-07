using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class SavedRecipesPage : ContentPage
    {
        private readonly ApiService _api;

        public SavedRecipesPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            LoadingIndicator.IsVisible = true;
            EmptyLabel.IsVisible       = false;
            RecipeList.Children.Clear();

            var recipes = await _api.GetSavedRecipesAsync();

            LoadingIndicator.IsVisible = false;

            if (recipes == null || recipes.Count == 0)
            {
                EmptyLabel.IsVisible = true;
                return;
            }

            foreach (var r in recipes.OrderByDescending(x => x.GeneratedAt))
                RecipeList.Children.Add(BuildRecipeCard(r));
        }

        private View BuildRecipeCard(SavedRecipeDto recipe)
        {
            var dateStr  = recipe.GeneratedAt.ToString("dd.MM.yyyy HH:mm");
            var nameText = string.IsNullOrWhiteSpace(recipe.Filter) ? "Recept" : recipe.Filter;

            // Header red: ime + datum + strelica
            var headerGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                ColumnSpacing = 8
            };

            var titleStack = new VerticalStackLayout { Spacing = 2 };
            titleStack.Add(new Label
            {
                Text           = nameText,
                FontSize       = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor      = (Color)(Application.Current!.Resources["AppTextPrimary"]),
                LineBreakMode  = LineBreakMode.WordWrap
            });
            titleStack.Add(new Label
            {
                Text      = dateStr,
                FontSize  = 11,
                TextColor = (Color)(Application.Current!.Resources["AppTextHint"])
            });

            var arrow = new Label
            {
                Text            = "›",
                FontSize        = 22,
                TextColor       = Color.FromArgb("#E63946"),
                VerticalOptions = LayoutOptions.Center
            };

            headerGrid.Add(titleStack);
            Grid.SetColumn(arrow, 1);
            headerGrid.Add(arrow);

            // Tekst recepta (sklopljeno)
            var recipeBody = new Label
            {
                Text          = recipe.RecipeJson,
                FontSize      = 12.5,
                TextColor     = (Color)(Application.Current!.Resources["AppTextPrimary"]),
                LineBreakMode = LineBreakMode.WordWrap,
                IsVisible     = false,
                Margin        = new Thickness(0, 8, 0, 0)
            };

            var separator = new BoxView
            {
                HeightRequest   = 1,
                BackgroundColor = (Color)(Application.Current!.Resources["AppBorder"]),
                Margin          = new Thickness(0, 8, 0, 0),
                IsVisible       = false
            };

            var cardContent = new VerticalStackLayout { Spacing = 0 };
            cardContent.Add(headerGrid);
            cardContent.Add(separator);
            cardContent.Add(recipeBody);

            var card = new Border
            {
                BackgroundColor = (Color)(Application.Current!.Resources["AppSurface"]),
                StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Stroke          = (Color)(Application.Current!.Resources["AppBorder"]),
                StrokeThickness = 1,
                Padding         = new Thickness(14, 12),
                Content         = cardContent
            };

            bool expanded = false;
            card.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    expanded          = !expanded;
                    recipeBody.IsVisible = expanded;
                    separator.IsVisible  = expanded;
                    arrow.Text           = expanded ? "∨" : "›";
                })
            });

            return card;
        }
    }
}
