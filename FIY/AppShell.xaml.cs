namespace FIY
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(GuideCatalog), typeof(GuideCatalog));

            Loaded += async (_, __) => //Load to Home Page on startup
            {
                await GoToAsync("//HomePage");
            };
        }

        // Source - https://stackoverflow.com/a/73924870
        // Posted by wonderboy
        // Retrieved 2026-04-30, License - CC BY-SA 4.0

        protected override void OnNavigating(ShellNavigatingEventArgs args)
        {
            base.OnNavigating(args);

            if (args.Source == ShellNavigationSource.ShellSectionChanged)
            {
                var navigation = Shell.Current.Navigation;
                var pages = navigation.NavigationStack;
                for (var i = pages.Count - 1; i >= 1; i--)
                {
                    navigation.RemovePage(pages[i]);
                }
            }
        }

    }
}
