using FIY.Models;
using FIY.Services;
using System.Collections.ObjectModel;

namespace FIY;

public partial class HomePage : ContentPage
{
    private readonly FirebaseHelper firebaseHelper = new FirebaseHelper();
    private List<Guide> _allGuides = new();

    public ObservableCollection<Guide> PopularGuides { get; set; } = new();

    public HomePage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        PopularGuides.Clear();
        _allGuides = await firebaseHelper.GetAllGuides();
        LoadPopularGuides();
    }

    // ─── POPULAR GUIDES ──────────────────────────────────────
    private void LoadPopularGuides()
    {
        PopularGuides.Clear();
        foreach (var guide in _allGuides
            .Where(g => g.Views >= 100)
            .OrderByDescending(g => g.Views)
            .Take(20))
        {
            PopularGuides.Add(guide);
        }
    }

    // ─── CATEGORY CARDS ──────────────────────────────────────
    private async void OnCategoryCardTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not string category) return;

        if (sender is Border card)
        {
            await card.ScaleTo(0.95, 80);
            await card.ScaleTo(1.0, 80);
        }

        await Shell.Current.GoToAsync(
            $"{nameof(GuideCatalog)}" +
            $"?query=&budget=&etc=" +
            $"&category={Uri.EscapeDataString(category)}");
    }

    // ─── SEARCH ──────────────────────────────────────────────
    private async void OnSearchPressed(object sender, EventArgs e)
    {
        string query = MainSearchBar?.Text?.Trim() ?? "";

        await Shell.Current.GoToAsync(
            $"{nameof(GuideCatalog)}" +
            $"?query={Uri.EscapeDataString(query)}" +
            $"&budget=&etc=&category=");
    }

    // ─── BROWSE ALL ──────────────────────────────────────────
    private async void OnBrowseCatalogClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            $"{nameof(GuideCatalog)}?query=&budget=&etc=&category=");
    }

    // ─── GUIDE CARD TAP ──────────────────────────────────────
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