using System.Collections.Generic;

namespace BusinessAsUsual.Web.Themes
{
    /// <summary>
    /// Serializable representation of a user-personalized theme, keyed by palette field name
    /// (e.g. "Primary", "Secondary", "Background"). Stored either in browser local storage or,
    /// once wired up, persisted server-side per user account.
    /// </summary>
    public class CustomThemeDefinition
    {
        public string Name { get; set; } = "My Custom Theme";

        public Dictionary<string, string> Light { get; set; } = new();

        public Dictionary<string, string> Dark { get; set; } = new();

        /// <summary>
        /// The ordered list of palette keys shown in the Custom Themes editor. Centralized here
        /// so the UI and the MudTheme conversion stay in sync.
        /// </summary>
        public static readonly string[] PaletteKeys = new[]
        {
            "Primary",
            "Secondary",
            "TextPrimary",
            "TextSecondary",
            "PrimaryContrastText",
            "SecondaryContrastText",
            "Background",
            "AppbarBackground",
            "DrawerBackground",
            "Success",
            "Warning",
            "Error",
            "Info",
        };

        public static CustomThemeDefinition CreateDefault(MudBlazor.MudTheme seed)
        {
            var def = new CustomThemeDefinition();
            foreach (var key in PaletteKeys)
            {
                def.Light[key] = GetPaletteValue(seed.PaletteLight, key) ?? "#1976d2";
                def.Dark[key] = GetPaletteValue(seed.PaletteDark, key) ?? "#90caf9";
            }
            return def;
        }

        private static string? GetPaletteValue(object palette, string key)
        {
            var prop = palette.GetType().GetProperty(key);
            var value = prop?.GetValue(palette);
            return value?.ToString();
        }

        public MudBlazor.MudTheme ToMudTheme()
        {
            var theme = new MudBlazor.MudTheme
            {
                PaletteLight = new MudBlazor.PaletteLight(),
                PaletteDark = new MudBlazor.PaletteDark(),
            };

            ApplyPalette(theme.PaletteLight, Light);
            ApplyPalette(theme.PaletteDark, Dark);

            return theme;
        }

        private static void ApplyPalette(object palette, Dictionary<string, string> values)
        {
            foreach (var kvp in values)
            {
                var prop = palette.GetType().GetProperty(kvp.Key);
                if (prop is not null && prop.CanWrite)
                {
                    // MudColor has an implicit conversion from string (hex), matching the
                    // palette property types (MudColor) on PaletteLight/PaletteDark.
                    prop.SetValue(palette, (MudBlazor.Utilities.MudColor)kvp.Value);
                }
            }
        }
    }
}
