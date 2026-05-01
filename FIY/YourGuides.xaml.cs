using System.Collections.ObjectModel;
using FIY.Models;
using FIY.Services;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace FIY;

public partial class YourGuides : ContentPage
{
    FirebaseHelper firebaseHelper = new FirebaseHelper();
    public ObservableCollection<Guide> YourGuidesCollection { get; set; } = new();

    public YourGuides()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        YourGuidesCollection.Clear();
        string ownerId = UserSession.GetOwnerId();
        var guides = await firebaseHelper.GetGuidesByOwnerId(ownerId);
        foreach (var guide in guides)
        {
            YourGuidesCollection.Add(guide);
        }
        EmptyStateView.IsVisible = YourGuidesCollection.Count == 0;
    }

    // ─── VIEW GUIDE (card tap) ───────────────────────────────
    private async void OnGuideCardTapped(object sender, TappedEventArgs e)
    {
        if (sender is Border card && card.BindingContext is Guide selectedGuide)
        {
            await card.ScaleTo(0.97, 80);
            await card.ScaleTo(1.0, 80);
            if (ShouldCountView(selectedGuide))
            {
                selectedGuide.Views++;
                try { await firebaseHelper.UpdateGuide(selectedGuide); } catch { }
            }
            await Navigation.PushAsync(new GuideInfo(selectedGuide));
        }
    }

    // ─── ADD ─────────────────────────────────────────────────
    private async void OnAddClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new CreateGuidePage());
    }

    private void OnAddPressed(object sender, EventArgs e)
    {
        if (sender is VisualElement element && element.Parent is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#3FA7F5");
            element.Scale = 0.95;
        }
    }

    private void OnAddReleased(object sender, EventArgs e)
    {
        if (sender is VisualElement element && element.Parent is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#5BB8FF");
            element.Scale = 1.0;
        }
    }

    // ─── DELETE ──────────────────────────────────────────────
    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is Guide selectedGuide)
        {
            bool confirm = await DisplayAlert(
                "Delete Guide",
                $"Are you sure you want to delete \"{selectedGuide.Title}\"?",
                "Yes",
                "No");

            if (!confirm)
                return;

            FirebaseHelper firebaseHelper = new FirebaseHelper();
            await firebaseHelper.DeleteGuide(selectedGuide.FirebaseKey);
            YourGuidesCollection.Remove(selectedGuide);
            EmptyStateView.IsVisible = YourGuidesCollection.Count == 0;
            

            var snackbar = Snackbar.Make(
                "Guide deleted successfully",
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
    }

    // ─── EDIT ────────────────────────────────────────────────
    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is Guide selectedGuide)
        {
            await Navigation.PushAsync(new EditGuidePage(selectedGuide));
        }
    }

    // ─── VIEW COUNTING ───────────────────────────────────────
    private bool ShouldCountView(Guide guide)
    {
        // Never count the owner viewing their own guide
        if (guide.OwnerId == UserSession.GetOwnerId())
            return false;

        // Never count the same guide twice from the same device
        string key = $"viewed_{guide.FirebaseKey}";
        if (Preferences.Get(key, false))
            return false;

        // Mark as viewed permanently on this device
        Preferences.Set(key, true);
        return true;
    }
}