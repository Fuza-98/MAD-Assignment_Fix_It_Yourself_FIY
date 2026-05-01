using FIY.Models;
using FIY.Services;

namespace FIY;

public partial class CreateGuidePage : ContentPage
{
    private readonly FirebaseHelper _firebaseHelper = new FirebaseHelper();

    // Tracks editor, removal flag, and local file path for upload
    private readonly List<(Editor DescEditor, bool IsRemoved, string LocalImagePath)> _stepData = new();
    

    public CreateGuidePage()
    {
        InitializeComponent();
        AddStepCard();
    }

    // ─── BACK ────────────────────────────────────────────────
    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    // ─── ADD STEP ────────────────────────────────────────────
    private void OnAddStepClicked(object sender, EventArgs e)
    {
        AddStepCard();
    }

    private void AddStepCard(string existingDescription = null, string existingImageUrl = null)
    {
        int stepNumber = StepsContainer.Children.Count + 1;

        // ── Description editor ──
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

        // ── Image preview ──
        var previewImage = new Image
        {
            Aspect = Aspect.AspectFill,
            HeightRequest = 180,
            IsVisible = false
        };
        var previewBorder = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            IsVisible = false,
            Content = previewImage
        };

        // If pre-filling from existing guide, show the remote image
        if (!string.IsNullOrWhiteSpace(existingImageUrl))
        {
            previewImage.Source = ImageSource.FromUri(new Uri(existingImageUrl));
            previewBorder.IsVisible = true;
        }

        // ── Image tap button ──
        var placeholderLabel = new Label
        {
            Text = string.IsNullOrWhiteSpace(existingImageUrl)
                ? "📷  Tap to add image"
                : "📷  Tap to change image",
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
        _stepData.Add((editor, false, null));

        imagePlaceholder.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
                await PickImage(stepIndex, previewImage, previewBorder, placeholderLabel))
        });

        // ── Remove button ──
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
            _stepData[stepIndex] = (null, true, null);
            RenumberSteps();
        };

        // ── Badge ──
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

        var stepDivider = new BoxView { HeightRequest = 1, Color = Color.FromArgb("#DCE8F7") };

        var stepBodyStack = new VerticalStackLayout
        {
            Padding = new Thickness(12, 10, 12, 12),
            Spacing = 10,
            Children = { imagePlaceholder, previewBorder, editorBorder }
        };

        var stepInner = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { stepHeaderGrid, stepDivider, stepBodyStack }
        };

        stepCard = new Border
        {
            BackgroundColor = Color.FromArgb("#F8FCFF"),
            Stroke = Color.FromArgb("#DCE8F7"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(0),
            Content = stepInner
        };

        StepsContainer.Add(stepCard);
        RenumberSteps();
    }

    private async Task PickImage(int stepIndex, Image previewImage,
    Border previewBorder, Label placeholderLabel)
    {
        try
        {
            string action = await DisplayActionSheet(
                "Add Image", "Cancel", null, "Take Photo", "Choose from Gallery");

            if (action == "Cancel" || action == null) return;

            FileResult result = null;

            if (action == "Take Photo")
            {
                var status = await Permissions.RequestAsync<Permissions.Camera>();
                if (status != PermissionStatus.Granted)
                {
                    await DisplayAlert("Permission Needed",
                        "Camera permission is required to take photos.", "OK");
                    return;
                }
                result = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                var status = await Permissions.RequestAsync<Permissions.StorageRead>();
                if (status != PermissionStatus.Granted)
                {
                    await DisplayAlert("Permission Needed",
                        "Storage permission is required to pick photos.", "OK");
                    return;
                }
                result = await MediaPicker.Default.PickPhotoAsync(
                    new MediaPickerOptions { Title = "Select a photo for this step" });
            }

            if (result == null) return;

            // Copy to cache so path stays stable
            var destPath = Path.Combine(FileSystem.CacheDirectory, result.FileName);
            using (var src = await result.OpenReadAsync())
            using (var dst = File.OpenWrite(destPath))
                await src.CopyToAsync(dst);

            // Show preview immediately
            previewImage.Source = null;
            previewImage.Source = ImageSource.FromFile(destPath);
            previewImage.IsVisible = true;
            previewBorder.IsVisible = true;
            placeholderLabel.Text = "📷  Tap to change image";

            // Store local path for upload on publish
            var (editor, isRemoved, _) = _stepData[stepIndex];
            _stepData[stepIndex] = (editor, isRemoved, destPath);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Could not load image: {ex.Message}", "OK");
        }
    }

    // ─── RENUMBER ────────────────────────────────────────────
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

    // ─── PUBLISH ─────────────────────────────────────────────
    private async void OnCreateClicked(object sender, EventArgs e)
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

        // Show loading indicator
        var publishButton = (Button)sender;
        publishButton.IsEnabled = false;
        publishButton.Text = "Uploading...";

        try
        {
            int hours = int.TryParse(HoursEntry.Text, out int h) ? h : 0;
            int minutes = int.TryParse(MinutesEntry.Text, out int m) ? m : 0;
            var ownerId = UserSession.GetOwnerId();

            var stepsList = new List<GuideStep>();
            int stepNumber = 1;

            foreach (var (editor, isRemoved, localPath) in _stepData)
            {
                if (isRemoved || editor == null) continue;

                string imageUrl = null;

                // Upload image to Firebase Storage if one was picked
                if (!string.IsNullOrWhiteSpace(localPath))
                {
                    try
                    {
                        imageUrl = await _firebaseHelper.UploadStepImage(localPath, ownerId);
                    }
                    catch
                    {
                        // Upload failed — save step without image rather than blocking
                    }
                }

                stepsList.Add(new GuideStep
                {
                    StepNumber = stepNumber++,
                    Description = editor.Text ?? string.Empty,
                    ImageUrl = imageUrl
                });
            }

            var guide = new Guide
            {
                OwnerId = ownerId,
                Author = AuthorEntry.Text,
                Title = TitleEntry.Text,
                Desc = DescriptionEntry.Text,
                SafetyTools = SafetyEntry.Text,
                Steps = string.Empty,
                StepsList = stepsList,
                Budget = BudgetEntry.Text,
                Category = CategoryPicker.SelectedItem?.ToString(),
                Etc = ((hours * 60) + minutes).ToString(),
                Views = 0
            };

            await _firebaseHelper.AddGuide(guide);
            await DisplayAlert("Guide Published", "Your guide has been saved successfully.", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Something went wrong: {ex.Message}", "OK");
            publishButton.IsEnabled = true;
            publishButton.Text = "Publish Guide";
        }
    }
}