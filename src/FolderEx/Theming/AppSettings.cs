namespace FolderEx.Theming;

public static class ThemePreset
{
    public const string Light = "Light";
    public const string Dark = "Dark";
    public const string Midnight = "Midnight";
    public const string Custom = "Custom";

    public static readonly string[] All = { Light, Dark, Midnight, Custom };
}

public sealed class AppSettings
{
    public string Preset { get; set; } = ThemePreset.Dark;

    public int Darkness { get; set; } = 58;

    public string Accent { get; set; } = "#7C9CFF";

    public string ImageSource { get; set; } = "";

    public string ImagePath { get; set; } = "";

    public int Strength { get; set; } = 35;

    public int Blur { get; set; } = 0;

    public int Radius { get; set; } = 14;

    public bool EffectEnabled { get; set; }

    public int EffectType { get; set; } = 1;

    public bool EffectClearAddress { get; set; } = true;
    public bool EffectClearBarBg { get; set; } = true;
    public bool EffectShowLine { get; set; }
    public bool EffectSmallBorder { get; set; }
    public bool EffectDarkRibbon { get; set; } = true;

    public double WindowWidth { get; set; } = 1180;
    public double WindowHeight { get; set; } = 760;
    public double WindowX { get; set; } = double.NaN;
    public double WindowY { get; set; } = double.NaN;
    public string WindowState { get; set; } = "Normal";

    public RegistrySnapshot? Snapshot { get; set; }

    public int ClampDarkness() => Math.Clamp(Darkness, 0, 100);
    public int ClampStrength() => Math.Clamp(Strength, 0, 100);
    public int ClampBlur() => Math.Clamp(Blur, 0, 48);
    public int ClampRadius() => Math.Clamp(Radius, 0, 26);

    public bool IsDark => ClampDarkness() >= 50;

    public void ApplyPreset(string preset)
    {
        switch (preset)
        {
            case ThemePreset.Light:
                Preset = ThemePreset.Light;
                Darkness = 8;
                Accent = "#3B6EF6";
                break;

            case ThemePreset.Dark:
                Preset = ThemePreset.Dark;
                Darkness = 58;
                Accent = "#7C9CFF";
                break;

            case ThemePreset.Midnight:
                Preset = ThemePreset.Midnight;
                Darkness = 96;
                Accent = "#5BE7C4";
                break;

            default:
                Preset = ThemePreset.Custom;
                break;
        }
    }

    public void MarkCustom() => Preset = ThemePreset.Custom;
}
