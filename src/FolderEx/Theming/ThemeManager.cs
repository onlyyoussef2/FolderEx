using System.Windows;
using System.Windows.Media;

namespace FolderEx.Theming;

public static class ThemeManager
{
    public const string KBackground = "Theme.Background";
    public const string KSurface = "Theme.Surface";
    public const string KElevated = "Theme.Elevated";
    public const string KRail = "Theme.Rail";
    public const string KBorder = "Theme.Border";
    public const string KBorderSoft = "Theme.BorderSoft";
    public const string KText = "Theme.Text";
    public const string KTextMuted = "Theme.TextMuted";
    public const string KTextFaint = "Theme.TextFaint";
    public const string KAccent = "Theme.Accent";
    public const string KAccentHover = "Theme.AccentHover";
    public const string KAccentPress = "Theme.AccentPress";
    public const string KAccentText = "Theme.AccentText";
    public const string KHover = "Theme.Hover";
    public const string KPress = "Theme.Press";
    public const string KSelected = "Theme.Selected";
    public const string KDisabled = "Theme.Disabled";
    public const string KRadius = "Theme.Radius";
    public const string KRadiusSmall = "Theme.RadiusSmall";

    public static event Action<AppSettings>? Changed;

    public static AppSettings Settings { get; private set; } = new();

    private static readonly Color[] LightBg = C(0xFFFFFF, 0xA9ACB5);
    private static readonly Color[] LightSurf = C(0xF6F7FA, 0xC3C6CE);
    private static readonly Color[] LightElev = C(0xFFFFFF, 0xD5D8DF);
    private static readonly Color[] LightRail = C(0xF0F1F5, 0xB2B5BE);
    private static readonly Color[] LightBord = C(0xE4E6EB, 0x8C8F98);
    private static readonly Color[] LightText = C(0x14151A, 0x0B0C0F);
    private static readonly Color[] LightMute = C(0x6A6D77, 0x3A3D45);

    private static readonly Color[] DarkBg = C(0x46474E, 0x000000);
    private static readonly Color[] DarkSurf = C(0x53545C, 0x101116);
    private static readonly Color[] DarkElev = C(0x62636C, 0x17181E);
    private static readonly Color[] DarkRail = C(0x3D3E45, 0x0A0A0D);
    private static readonly Color[] DarkBord = C(0x74757E, 0x2A2B32);
    private static readonly Color[] DarkText = C(0xF4F4F7, 0xFFFFFF);
    private static readonly Color[] DarkMute = C(0xC7C8D0, 0x969AA5);

    private static Color[] C(uint a, uint b) => new[] { FromHex(a), FromHex(b) };

    public static void Apply(AppSettings settings)
    {
        Settings = settings;
        var t = settings.ClampDarkness() / 100.0;
        var isDark = settings.IsDark;

        var bg = Lerp(isDark ? DarkBg : LightBg, t);
        var surf = Lerp(isDark ? DarkSurf : LightSurf, t);
        var elev = Lerp(isDark ? DarkElev : LightElev, t);
        var rail = Lerp(isDark ? DarkRail : LightRail, t);
        var border = Lerp(isDark ? DarkBord : LightBord, t);
        var text = Lerp(isDark ? DarkText : LightText, t);
        var muted = Lerp(isDark ? DarkMute : LightMute, t);

        var faint = Mix(text, bg, 0.42);
        var accent = ParseHex(settings.Accent, isDark ? Colors.White : Color.FromRgb(0x14, 0x15, 0x1A));
        if (accent.A == 0) accent = Colors.White;
        var accentHover = Mix(accent, Colors.White, 0.16);
        var accentPress = Mix(accent, Colors.Black, 0.20);
        var accentText = Luminance(accent) > 0.58 ? Color.FromRgb(12, 13, 16) : Colors.White;

        var hover = Mix(bg, accent, 0.20);
        var press = Mix(bg, accent, 0.34);
        var selected = Mix(bg, accent, 0.28);

        var res = Application.Current.Resources;
        res[KBackground] = Brush(bg, 255);
        res[KSurface] = Brush(surf, 255);
        res[KElevated] = Brush(elev, 255);
        res[KRail] = Brush(rail, 255);
        res[KBorder] = Brush(border, 255);
        res[KBorderSoft] = Brush(Mix(border, bg, 0.45), 255);
        res[KText] = Brush(text, 255);
        res[KTextMuted] = Brush(muted, 255);
        res[KTextFaint] = Brush(faint, 255);
        res[KAccent] = Brush(accent, 255);
        res[KAccentHover] = Brush(accentHover, 255);
        res[KAccentPress] = Brush(accentPress, 255);
        res[KAccentText] = Brush(accentText, 255);
        res[KHover] = Brush(hover, 255);
        res[KPress] = Brush(press, 255);
        res[KSelected] = Brush(selected, 255);
        res[KDisabled] = Brush(muted, 140);

        var radius = settings.ClampRadius();
        res[KRadius] = new CornerRadius(radius);
        res[KRadiusSmall] = new CornerRadius(Math.Max(0, radius - 6));

        Changed?.Invoke(settings);
    }

    public static Color FromHex(uint rgb) => Color.FromRgb(
        (byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));

    public static Color ParseHex(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        var s = hex.Trim().TrimStart('#');
        if (s.Length == 3)
            s = $"{s[0]}{s[0]}{s[1]}{s[1]}{s[2]}{s[2]}";
        if (s.Length == 8)
            s = s[..6];
        if (s.Length != 6) return fallback;
        return uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out var v)
            ? FromHex(v)
            : fallback;
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Color Lerp(Color[] stops, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Mix(stops[0], stops[1], t);
    }

    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        byte Mix1(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return Color.FromArgb(
            Mix1(a.A, b.A), Mix1(a.R, b.R), Mix1(a.G, b.G), Mix1(a.B, b.B));
    }

    public static double Luminance(Color c) =>
        (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    private static SolidColorBrush Brush(Color c, byte alpha)
    {
        var clone = c;
        clone.A = alpha;
        var brush = new SolidColorBrush(clone);
        brush.Freeze();
        return brush;
    }

    public static Color ContrastText(Color background) =>
        Luminance(background) > 0.55 ? Color.FromRgb(16, 17, 21) : Colors.White;

    public static readonly string[] AccentPalette =
    {
        "#7C9CFF", "#5BE7C4", "#FFB454", "#FF6B6B", "#C084FC",
        "#4FD1FF", "#F472B6", "#A3E635", "#E8E8ED", "#FF922B",
    };

    public static List<Core.AccentOption> AccentOptions() =>
        AccentPalette.Select(hex => new Core.AccentOption { Hex = hex }).ToList();
}
