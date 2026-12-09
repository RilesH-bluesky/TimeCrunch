using MudBlazor;

namespace TimeCrunch.Components.Layout
{
    // 
    // The app's look in one place: an indigo/teal palette for light and dark mode.
    // Change colors here and every page follows.
    // 
    public static class AppTheme
    {
        public static readonly MudTheme Theme = new()
        {
            PaletteLight = new PaletteLight
            {
                Primary = "#3F51B5",
                Secondary = "#00897B",
                Background = "#F4F5FA",
                Surface = "#FFFFFF",
                AppbarBackground = "#3F51B5",
                AppbarText = "#FFFFFF",
                DrawerBackground = "#FFFFFF"
            },
            PaletteDark = new PaletteDark
            {
                Primary = "#8C9EFF",
                // Dark text on the light indigo: white on #8C9EFF is only 2.48:1 (WCAG needs 4.5:1).
                PrimaryContrastText = "#0F1118",
                Secondary = "#4DB6AC",
                Background = "#0F1118",
                Surface = "#181B25",
                AppbarBackground = "#181B25",
                AppbarText = "#E6E8F0",
                DrawerBackground = "#141720",
                DrawerText = "#C9CDDB",
                TextPrimary = "#E6E8F0",
                TextSecondary = "#A3A9BC",
                ActionDefault = "#A3A9BC",
                LinesDefault = "#262A38",
                TableLines = "#262A38",
                Divider = "#262A38",
                DividerLight = "#1F2330"
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "10px"
            }
        };
    }
}
