using FIY.Models;
using FIY.Services;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace FIY;

public partial class EditGuidePage : ContentPage
{
    private readonly Guide _guide;
    private readonly FirebaseHelper _firebaseHelper = new FirebaseHelper();

    private readonly List<(Editor DescEditor, bool IsRemoved, string LocalImagePath, string ExistingImageUrl)> _stepData = new();
    

    public EditGuidePage(Guide guide)
    {
        InitializeComponent();
        _guide = guide;

        AuthorEntry.Text = guide.Author;
        TitleEntry.Text = guide.Title;
        DescriptionEntry.Text = guide.Desc;
        SafetyEntry.Text = guide.SafetyTools;
        BudgetEntry.Text = guide.Budget;

        if (int.TryParse(guide.Etc, out int totalMins))
        {
            HoursEntry.Text = (totalMins / 60).ToString();
            MinutesEntry.Text = (totalMins % 60).ToString();
        }

        // Pre-fill category picker
        if (!string.IsNullOrWhiteSpace(guide.Category))
        {
            var idx = CategoryPicker.Items.IndexOf(guide.Category);
            if (idx >= 0) CategoryPicker.SelectedIndex = idx;
        }

        if (guide.StepsList != null && guide.StepsList.Count > 0)
        {
            foreach (var step in guide.StepsList.OrderBy(s => s.StepNumber))
                AddStepCard(step.Description, step.ImageUrl);
        }
        else
        {
            AddStepCard();
        }
    }

    private async void OnBackClicked(object sender, EventArgs e) => await Navigation.PopAsync();
    private void OnAddStepClicked(object sender, EventArgs e) => AddStepCard();

    private void AddStepCard(string existingDescription = null, string existingImageUrl = null)
    {
        int stepNumber = StepsContainer.Children.Count + 1;

        var editor = new Editor
        {
            Placeholder = "Describe this step...",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#1F1F1F"),
            PlaceholderColor = Color.FromArgb("#9CA8B5"),
            FontSize = 14,
            MinimumHeightRequest = 60,
            AutoSize = EditorAutoSizeOption.TextChanges,
            Text = existingDescription ?? string.Empty
        };

        var editorBorder = new Border
        {
            BackgroundColor = Color.FromArgb("#F4F7FB"),
            Stroke = Color.FromArgb("#E1ECF8"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 8),
            Content = editor
        };

        var previewImage = new Image { Aspect = Aspect.AspectFill, HeightRequest = 180 };
        var previewBorder = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            IsVisible = false,
            Content = previewImage
        };

        if (!string.IsNullOrWhiteSpace(existingImageUrl))
        {
            previewImage.Source = ImageSource.FromUri(new Uri(existingImageUrl));
            previewBorder.IsVisible = true;
        }

        var placeholderLabel = new Label
        {
            Text = string.IsNullOrWhiteSpace(existingImageUrl) ? "📷  Tap to add image" : "📷  Tap to change image",
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#5A8FC9"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        var imagePlaceholder = new Border
        {
            BackgroundColor = Color.FromArgb("#EEF6FF"),
            Stroke = Color.FromArgb("#C8DEFF"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            HeightRequest = 46,
            Padding = new Thickness(12, 0),
            Content = placeholderLabel
        };

        int stepIndex = _stepData.Count;
        _stepData.Add((editor, false, null, existingImageUrl));

        imagePlaceholder.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
                await PickImage(stepIndex, previewImage, previewBorder, placeholderLabel))
        });

        var removeButton = new Button
        {
            Text = "✕  Remove",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#EF4444"),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 32,
            HorizontalOptions = LayoutOptions.End
        };

        Border stepCard = null;
        removeButton.Clicked += (s, e) =>
        {
            StepsContainer.Remove(stepCard);
            _stepData[stepIndex] = (null, true, null, null);
            RenumberSteps();
        };

        var stepBadge = new Border
        {
            BackgroundColor = Color.FromArgb("#58A6FF"),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
            WidthRequest = 26,
            HeightRequest = 26,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = stepNumber.ToString(),
                TextColor = Colors.White,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var stepLabel = new Label
        {
            Text = $"Step {stepNumber}",
            TextColor = Color.FromArgb("#2C5FA8"),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            VerticalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0)
        };

        var stepHeaderGrid = new Grid
        {
            BackgroundColor = Color.FromArgb("#EEF6FF"),
            Padding = new Thickness(12, 10),
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        stepHeaderGrid.Add(stepBadge, 0);
        stepHeaderGrid.Add(stepLabel, 1);
        stepHeaderGrid.Add(removeButton, 2);

        stepCard = new Border
        {
            BackgroundColor = Color.FromArgb("#F8FCFF"),
            Stroke = Color.FromArgb("#DCE8F7"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(0),
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    stepHeaderGrid,
                    new BoxView { HeightRequest = 1, Color = Color.FromArgb("#DCE8F7") },
                    new VerticalStackLayout
                    {
                        Padding = new Thickness(12, 10, 12, 12),
                        Spacing = 10,
                        Children = { imagePlaceholder, previewBorder, editorBorder }
                    }
                }
            }
        };

        StepsContainer.Add(stepCard);
        RenumberSteps();
    }

    private async Task PickImage(int stepIndex, Image previewImage, Border previewBorder, Label placeholderLabel)
    {
        try
        {
            string action = await DisplayActionSheet("Add Image", "Cancel", null, "Take Photo", "Choose from Gallery");
            if (action == "Cancel" || action == null) return;

            FileResult result = action == "Take Photo"
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await MediaPicker.Default.PickPhotoAsync();

            if (result == null) return;

            var destPath = Path.Combine(FileSystem.CacheDirectory, result.FileName);
            using (var src = await result.OpenReadAsync())
            using (var dst = File.OpenWrite(destPath))
                await src.CopyToAsync(dst);

            previewImage.Source = null;
            previewImage.Source = ImageSource.FromFile(destPath);
            previewBorder.IsVisible = true;
            placeholderLabel.Text = "Tap to change image";

            var (editor, isRemoved, _, existingUrl) = _stepData[stepIndex];
            _stepData[stepIndex] = (editor, isRemoved, destPath, existingUrl);
        }
        catch (Exception ex)
        {
            var snackbar = Snackbar.Make(
                $"Could not load image: {ex.Message}",
                duration: TimeSpan.FromSeconds(4),
                visualOptions: new SnackbarOptions
                {
                    BackgroundColor = Color.FromArgb("#7F1D1D"),
                    TextColor = Colors.White,
                    CornerRadius = new CornerRadius(16),
                    Font = Microsoft.Maui.Font.SystemFontOfSize(14)
                });
            await snackbar.Show();
        }
    }

    private void RenumberSteps()
    {
        int n = 1;
        foreach (var child in StepsContainer.Children)
        {
            if (child is Border stepCard &&
                stepCard.Content is VerticalStackLayout inner &&
                inner.Children[0] is Grid headerGrid)
            {
                if (headerGrid.Children[0] is Border badge && badge.Content is Label badgeLabel)
                    badgeLabel.Text = n.ToString();
                if (headerGrid.Children[1] is Label stepLabel)
                    stepLabel.Text = $"Step {n}";
                n++;
            }
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AuthorEntry.Text))
        {
            await DisplayAlert("Missing Info", "Please fill in the Author field.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await DisplayAlert("Missing Info", "Please fill in the Title field.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(DescriptionEntry.Text))
        {
            await DisplayAlert("Missing Info", "Please fill in the Description field.", "OK");
            return;
        }
        if (CategoryPicker.SelectedIndex < 0)
        {
            await DisplayAlert("Missing Info", "Please select a Category.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(BudgetEntry.Text))
        {
            await DisplayAlert("Missing Info", "Please fill in the Budget field.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(SafetyEntry.Text))
        {
            await DisplayAlert("Missing Info", "Please fill in the Safety & Tools field.", "OK");
            return;
        }
        bool hasAtLeastOneStep = _stepData.Any(s =>
            !s.IsRemoved && s.DescEditor != null &&
            !string.IsNullOrWhiteSpace(s.DescEditor.Text));
        if (!hasAtLeastOneStep)
        {
            await DisplayAlert("Missing Info", "Please add at least one step with a description.", "OK");
            return;
        }

        var saveButton = (Button)sender;
        saveButton.IsEnabled = false;
        saveButton.Text = "Saving...";

        try
        {
            int hours = int.TryParse(HoursEntry.Text, out int h) ? h : 0;
            int minutes = int.TryParse(MinutesEntry.Text, out int m) ? m : 0;
            var ownerId = _guide.OwnerId;

            var stepsList = new List<GuideStep>();
            int stepNumber = 1;

            foreach (var (editor, isRemoved, localPath, existingUrl) in _stepData)
            {
                if (isRemoved || editor == null) continue;

                string imageUrl = existingUrl;

                if (!string.IsNullOrWhiteSpace(localPath))
                {
                    try
                    {
                        imageUrl = await _firebaseHelper.UploadStepImage(localPath, ownerId);
                        if (!string.IsNullOrWhiteSpace(existingUrl))
                            await _firebaseHelper.DeleteStepImage(existingUrl);
                    }
                    catch { }
                }

                stepsList.Add(new GuideStep
                {
                    StepNumber = stepNumber++,
                    Description = editor.Text ?? string.Empty,
                    ImageUrl = imageUrl
                });
            }

            _guide.Author = AuthorEntry.Text;
            _guide.Title = TitleEntry.Text;
            _guide.Desc = DescriptionEntry.Text;
            _guide.SafetyTools = SafetyEntry.Text;
            _guide.Budget = BudgetEntry.Text;
            _guide.Category = CategoryPicker.SelectedItem?.ToString();
            _guide.Etc = ((hours * 60) + minutes).ToString();
            _guide.StepsList = stepsList;

            await _firebaseHelper.UpdateGuide(_guide);
            await Navigation.PopAsync();

            var snackbar = Snackbar.Make(
                "Guide updated successfully ✓",
                duration: TimeSpan.FromSeconds(3),
                visualOptions: new SnackbarOptions
                {
                    BackgroundColor = Color.FromArgb("#1A1A2E"),
                    TextColor = Colors.White,
                    CornerRadius = new CornerRadius(16),
                    Font = Microsoft.Maui.Font.SystemFontOfSize(14)
                });
            await snackbar.Show();
        }
        catch (Exception ex)
        {
            var snackbar = Snackbar.Make(
                $"Something went wrong: {ex.Message}",
                duration: TimeSpan.FromSeconds(4),
                visualOptions: new SnackbarOptions
                {
                    BackgroundColor = Color.FromArgb("#7F1D1D"),
                    TextColor = Colors.White,
                    CornerRadius = new CornerRadius(16),
                    Font = Microsoft.Maui.Font.SystemFontOfSize(14)
                });
            await snackbar.Show();
            saveButton.IsEnabled = true;
            saveButton.Text = "Save Changes";
        }
    }
}