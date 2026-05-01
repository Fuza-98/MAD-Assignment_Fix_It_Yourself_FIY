using FIY.Models;

namespace FIY;

public partial class GuideInfo : ContentPage
{
    private readonly Guide _guide;

    public GuideInfo(Guide guide)
    {
        InitializeComponent();
        _guide = guide;
        BindingContext = guide;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RenderSteps();
    }

    private void RenderSteps()
    {
        StepsContainer.Children.Clear();

        // ── Structured steps ─────────────────────────────────
        if (_guide.StepsList != null && _guide.StepsList.Count > 0)
        {
            foreach (var step in _guide.StepsList.OrderBy(s => s.StepNumber))
            {
                // Badge
                var badge = new Border
                {
                    BackgroundColor = Color.FromArgb("#58A6FF"),
                    StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                    WidthRequest = 26,
                    HeightRequest = 26,
                    VerticalOptions = LayoutOptions.Center,
                    Content = new Label
                    {
                        Text = step.StepNumber.ToString(),
                        TextColor = Colors.White,
                        FontSize = 13,
                        FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment = TextAlignment.Center,
                        VerticalTextAlignment = TextAlignment.Center
                    }
                };

                var stepLabel = new Label
                {
                    Text = $"Step {step.StepNumber}",
                    TextColor = Color.FromArgb("#2C5FA8"),
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    VerticalTextAlignment = TextAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0)
                };

                var headerGrid = new Grid
                {
                    BackgroundColor = Color.FromArgb("#EEF6FF"),
                    Padding = new Thickness(12, 10),
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Star }
                    }
                };
                headerGrid.Add(badge, 0);
                headerGrid.Add(stepLabel, 1);

                var divider = new BoxView { HeightRequest = 1, Color = Color.FromArgb("#DCE8F7") };

                var bodyStack = new VerticalStackLayout
                {
                    Padding = new Thickness(12, 10, 12, 12),
                    Spacing = 10
                };

                // ── Step image from Firebase Storage URL ──
                if (!string.IsNullOrWhiteSpace(step.ImageUrl))
                {
                    var img = new Image
                    {
                        Source = ImageSource.FromUri(new Uri(step.ImageUrl)),
                        Aspect = Aspect.AspectFill,
                        HeightRequest = 200
                    };

                    var imgBorder = new Border
                    {
                        StrokeThickness = 0,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                        Content = img
                    };

                    bodyStack.Children.Add(imgBorder);
                }

                // ── Description ──
                if (!string.IsNullOrWhiteSpace(step.Description))
                {
                    bodyStack.Children.Add(new Label
                    {
                        Text = step.Description,
                        FontSize = 14,
                        TextColor = Color.FromArgb("#2D3748"),
                        LineBreakMode = LineBreakMode.WordWrap,
                        LineHeight = 1.6
                    });
                }

                var stepInner = new VerticalStackLayout
                {
                    Spacing = 0,
                    Children = { headerGrid, divider, bodyStack }
                };

                var stepCard = new Border
                {
                    BackgroundColor = Color.FromArgb("#F8FCFF"),
                    Stroke = Color.FromArgb("#DCE8F7"),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                    Padding = new Thickness(0),
                    Content = stepInner
                };

                StepsContainer.Children.Add(stepCard);
            }
        }
        // ── Legacy plain-text fallback ────────────────────────
        else if (!string.IsNullOrWhiteSpace(_guide.Steps))
        {
            StepsContainer.Children.Add(new Label
            {
                Text = _guide.Steps,
                FontSize = 14,
                TextColor = Color.FromArgb("#2D3748"),
                LineBreakMode = LineBreakMode.WordWrap,
                LineHeight = 1.6
            });
        }
        else
        {
            StepsContainer.Children.Add(new Label
            {
                Text = "No steps provided.",
                FontSize = 14,
                TextColor = Color.FromArgb("#9CA8B5"),
                FontAttributes = FontAttributes.Italic
            });
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}