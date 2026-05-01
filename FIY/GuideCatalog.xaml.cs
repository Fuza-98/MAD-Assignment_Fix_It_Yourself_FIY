using FIY.Models;
using FIY.Services;
using System.Collections.ObjectModel;

namespace FIY;

[QueryProperty(nameof(SearchQuery), "query")]
[QueryProperty(nameof(BudgetQuery), "budget")]
[QueryProperty(nameof(EtcQuery), "etc")]
[QueryProperty(nameof(CategoryQuery), "category")]
public partial class GuideCatalog : ContentPage
{
    private readonly FirebaseHelper firebaseHelper = new FirebaseHelper();
    private List<Guide> allGuides = new();

    public ObservableCollection<Guide> PopularGuides { get; set; } = new();

    private string searchQuery = string.Empty;
    public string SearchQuery
    {
        get => searchQuery;
        set
        {
            searchQuery = Uri.UnescapeDataString(value ?? string.Empty);
            if (MainSearchBar != null)
                MainSearchBar.Text = searchQuery;
            ApplySearchAndFilter();
        }
    }

    private string budgetQuery = string.Empty;
    public string BudgetQuery
    {
        get => budgetQuery;
        set
        {
            budgetQuery = Uri.UnescapeDataString(value ?? string.Empty);
            if (BudgetFilterEntry != null)
                BudgetFilterEntry.Text = budgetQuery;
            ApplySearchAndFilter();
        }
    }

    private string etcQuery = string.Empty;
    public string EtcQuery
    {
        get => etcQuery;
        set
        {
            etcQuery = Uri.UnescapeDataString(value ?? string.Empty);
            if (int.TryParse(etcQuery, out int totalMins) && totalMins > 0)
            {
                if (EtcHoursEntry != null)
                    EtcHoursEntry.Text = (totalMins / 60).ToString();
                if (EtcFilterEntry != null)
                    EtcFilterEntry.Text = (totalMins % 60).ToString();
            }
            ApplySearchAndFilter();
        }
    }

    private string categoryQuery = string.Empty;
    public string CategoryQuery
    {
        get => categoryQuery;
        set
        {
            categoryQuery = Uri.UnescapeDataString(value ?? string.Empty);
            // Pre-select the picker if a category was passed in
            if (!string.IsNullOrWhiteSpace(categoryQuery))
            {
                // Pre-select picker
                if (CategoryFilterPicker != null)
                {
                    var idx = CategoryFilterPicker.Items.IndexOf(categoryQuery);
                    if (idx >= 0) CategoryFilterPicker.SelectedIndex = idx;
                }
                // Light up the matching chip
                OnCategoryChipTapped(ChipAll, new TappedEventArgs(categoryQuery));
            }
            ApplySearchAndFilter();
        }
    }

    public GuideCatalog()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        allGuides = await firebaseHelper.GetAllGuides();
        allGuides = allGuides.OrderByDescending(g => g.Views).ToList();
        ApplySearchAndFilter();
    }

    private void DisplayGuides(IEnumerable<Guide> guides)
    {
        PopularGuides.Clear();
        foreach (var guide in guides)
            PopularGuides.Add(guide);
    }

    private void ApplySearchAndFilter()
    {
        if (MainSearchBar == null || BudgetFilterEntry == null || EtcFilterEntry == null)
            return;

        string searchText = MainSearchBar.Text?.Trim() ?? "";
        string budgetText = BudgetFilterEntry.Text?.Trim() ?? "";
        string selectedCategory = CategoryFilterPicker?.SelectedIndex >= 0
            ? CategoryFilterPicker.SelectedItem?.ToString() ?? ""
            : categoryQuery;

        IEnumerable<Guide> filtered = allGuides;

        // Category filter
        if (!string.IsNullOrWhiteSpace(selectedCategory))
        {
            filtered = filtered.Where(g =>
                !string.IsNullOrWhiteSpace(g.Category) &&
                g.Category.Equals(selectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        // Text search
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            filtered = filtered.Where(g =>
                (!string.IsNullOrWhiteSpace(g.Title) &&
                 g.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase)) 
            );
        }

        // Budget filter
        if (!string.IsNullOrWhiteSpace(budgetText))
        {
            filtered = filtered.Where(g =>
                !string.IsNullOrWhiteSpace(g.Budget) &&
                g.Budget.Contains(budgetText, StringComparison.OrdinalIgnoreCase));
        }

        // Time filter
        int filterH = int.TryParse(EtcHoursEntry?.Text?.Trim(), out int fh) ? fh : 0;
        int filterM = int.TryParse(EtcFilterEntry?.Text?.Trim(), out int fm) ? fm : 0;
        int filterTotalMins = (filterH * 60) + filterM;

        if (filterTotalMins > 0)
        {
            filtered = filtered.Where(g =>
                int.TryParse(g.Etc, out int guideMins) &&
                guideMins == filterTotalMins);
        }

        filtered = filtered.OrderByDescending(g => g.Views);
        DisplayGuides(filtered);
    }

    // ─── NAVIGATION ──────────────────────────────────────────
    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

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
    // ─── CATEGORY CHIPS ──────────────────────────────────────
    private void OnCategoryChipTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not string category) return;

        // Update categoryQuery and reset picker
        categoryQuery = category == "All" ? "" : category;
        if (CategoryFilterPicker != null) CategoryFilterPicker.SelectedIndex = -1;

        // Update chip styles
        var chips = new Dictionary<string, Border>
        {
            { "All",         ChipAll },
            { "Laptop",      ChipLaptop },
            { "Desktop",     ChipDesktop },
            { "Console",     ChipConsole },
            { "Peripherals", ChipPeripherals }   
        };

        foreach (var (key, chip) in chips)
        {
            bool isActive = key == category;
            chip.BackgroundColor = isActive ? Color.FromArgb("#2D9CFF") : Color.FromArgb("#EEF5FF");
            if (chip.Content is Label label)
                label.TextColor = isActive ? Colors.White : Color.FromArgb("#2C5FA8");
        }

        ApplySearchAndFilter();
    }

    // ─── SEARCH ──────────────────────────────────────────────
    private void OnSearchPressed(object sender, EventArgs e)
    {
        // Clear category filter when user does a fresh search
        // so the search isn't confined to whatever category was pre-selected
        if (!string.IsNullOrWhiteSpace(MainSearchBar?.Text?.Trim()))
        {
            categoryQuery = string.Empty;
            if (CategoryFilterPicker != null) CategoryFilterPicker.SelectedIndex = -1;
            OnCategoryChipTapped(ChipAll, new TappedEventArgs("All"));
        }
        ApplySearchAndFilter();
    }
    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ApplySearchAndFilter();

    // ─── FILTER POPUP ────────────────────────────────────────
    private void OnFilterClicked(object sender, EventArgs e) => FilterPopupOverlay.IsVisible = true;
    private void OnCloseFilterPopupClicked(object sender, EventArgs e) => FilterPopupOverlay.IsVisible = false;

    private void OnApplyFilterClicked(object sender, EventArgs e)
    {
        ApplySearchAndFilter();
        FilterPopupOverlay.IsVisible = false;
    }

    private void OnClearFilterClicked(object sender, EventArgs e)
    {
        BudgetFilterEntry.Text = string.Empty;
        EtcHoursEntry.Text = string.Empty;
        EtcFilterEntry.Text = string.Empty;
        if (CategoryFilterPicker != null) CategoryFilterPicker.SelectedIndex = -1;
        categoryQuery = string.Empty;
        ApplySearchAndFilter();
    }

    private void OnFilterPressed(object sender, EventArgs e)
    {
        if (sender is ImageButton button && button.Parent is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#D5D5D5");
            button.Scale = 0.94;
        }
    }

    private void OnFilterReleased(object sender, EventArgs e)
    {
        if (sender is ImageButton button && button.Parent is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#EAEAEA");
            button.Scale = 1.0;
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