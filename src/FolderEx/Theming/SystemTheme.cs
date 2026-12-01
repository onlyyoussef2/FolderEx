using System.Diagnostics;
using System.Globalization;
using System.Windows.Media;
using FolderEx.Services;
using Microsoft.Win32;

namespace FolderEx.Theming;

public static class SystemTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    private const string DwmKey = @"Software\Microsoft\Windows\DWM";
    private const string ColorsKey = @"Control Panel\Colors";
    private const string DesktopKey = @"Control Panel\Desktop";

    private static readonly (string Key, string Name)[] Flags =
    {
        (PersonalizeKey, "AppsUseLightTheme"),
        (PersonalizeKey, "SystemUsesLightTheme"),
    };

    private static readonly (string Key, string Name)[] AccentValues =
    {
        (AccentKey, "AccentColorMenu"),
        (AccentKey, "StartColorMenu"),
        (AccentKey, "AccentPalette"),
        (DwmKey, "AccentColor"),
    };

    private static readonly (string Name, int Lr, int Lg, int Lb, int Dr, int Dg, int Db, bool Accent)[] Classic =
    {
        ("ActiveBorder",        180, 180, 180,   70,  70,  70, false),
        ("AppWorkspace",        171, 171, 171,   45,  45,  45, false),
        ("Background",            0,   0,   0,    0,   0,   0, false),
        ("ButtonAlternateFace",   0,   0,   0,    0,   0,   0, false),
        ("ButtonDkShadow",      105, 105, 105,    0,   0,   0, false),
        ("ButtonFace",          240, 240, 240,   43,  43,  43, false),
        ("ButtonHilight",       255, 255, 255,   90,  90,  90, false),
        ("ButtonLight",         227, 227, 227,   62,  62,  62, false),
        ("ButtonShadow",        160, 160, 160,   24,  24,  24, false),
        ("ButtonText",            0,   0,   0,  240, 240, 240, false),
        ("GradientInactiveTitle",215, 228, 242,  70,  70,  70, false),
        ("GrayText",            109, 109, 109,  130, 130, 130, false),
        ("InactiveBorder",      244, 247, 252,   70,  70,  70, false),
        ("InactiveTitle",       191, 205, 219,   60,  60,  60, false),
        ("InactiveTitleText",     0,   0,   0,  210, 210, 210, false),
        ("InfoText",              0,   0,   0,  240, 240, 240, false),
        ("InfoWindow",          255, 255, 225,   43,  43,  43, false),
        ("Menu",                240, 240, 240,   43,  43,  43, false),
        ("MenuBar",             240, 240, 240,   43,  43,  43, false),
        ("MenuText",              0,   0,   0,  240, 240, 240, false),
        ("Scrollbar",           200, 200, 200,   60,  60,  60, false),
        ("TitleText",             0,   0,   0,  255, 255, 255, false),
        ("Window",              255, 255, 255,   32,  32,  32, false),
        ("WindowFrame",         100, 100, 105,   90,  90,  95, false),
        ("WindowText",            0,   0,   0,  240, 240, 240, false),

        ("ActiveTitle",           0,   0,   0,    0,   0,   0, true),
        ("GradientActiveTitle",   0,   0,   0,    0,   0,   0, true),
        ("Hilight",               0,   0,   0,    0,   0,   0, true),
        ("HilightText",           0,   0,   0,    0,   0,   0, true),
        ("HotTrackingColor",      0,   0,   0,    0,   0,   0, true),
        ("MenuHilight",           0,   0,   0,    0,   0,   0, true),
    };

    public static RegistrySnapshot Snapshot()
    {
        var snap = new RegistrySnapshot();

        foreach (var (key, name) in Flags)
            snap.Values.Add(ReadValue(key, name));

        foreach (var (key, name) in AccentValues)
            snap.Values.Add(ReadValue(key, name));

        foreach (var (name, _, _, _, _, _, _, _) in Classic)
            snap.Values.Add(ReadValue(ColorsKey, name));

        try
        {
            using var desk = Registry.CurrentUser.OpenSubKey(DesktopKey);
            var wall = desk?.GetValue("Wallpaper", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            snap.Wallpaper = wall ?? "";
            snap.WallpaperExisted = wall is not null;
        }
        catch { }

        return snap;
    }

    public static void Apply(AppSettings s)
    {
        s.Snapshot ??= Snapshot();

        var accent = ThemeManager.ParseHex(s.Accent, Color.FromRgb(0x7C, 0x9C, 0xFF));
        var darkness = s.ClampDarkness();
        var dark = s.IsDark;
        var flag = dark ? 0u : 1u;

        WriteDword(PersonalizeKey, "AppsUseLightTheme", flag);
        WriteDword(PersonalizeKey, "SystemUsesLightTheme", flag);

        var menuDword = ToDword(accent);
        WriteDword(AccentKey, "AccentColorMenu", menuDword);
        WriteDword(AccentKey, "StartColorMenu", ToDword(ThemeManager.Mix(accent, Colors.Black, 0.22)));
        WriteBinary(AccentKey, "AccentPalette", BuildPalette(accent, OriginalPalette(s)));
        WriteDword(DwmKey, "AccentColor", menuDword);

        foreach (var (name, rgb) in ClassicColors(darkness, accent))
            WriteString(ColorsKey, name, rgb);

        Win32.BroadcastSettingChange("ImmersiveColorSet");
        Win32.BroadcastSystemColors();
    }

    public static bool Reset(AppSettings s)
    {
        var snap = s.Snapshot;
        if (snap is null) return true;

        var clean = true;

        foreach (var v in snap.Values)
        {
            try
            {
                if (!v.Existed || v.Kind == "Missing")
                {
                    using var missing = Registry.CurrentUser.OpenSubKey(v.Key, writable: true);
                    missing?.DeleteValue(v.Name, false);
                    continue;
                }

                WriteValue(v.Key, v.Name, v.Kind, v.Data);
            }
            catch
            {
                clean = false;
            }
        }

        if (clean) s.Snapshot = null;

        Win32.BroadcastSettingChange("ImmersiveColorSet");
        Win32.BroadcastSystemColors();
        return clean;
    }

    public static bool IsInSync(AppSettings s)
    {
        if (s.Snapshot is null) return false;

        try
        {
            using var p = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            if (p?.GetValue("AppsUseLightTheme") is not int flag || flag != (s.IsDark ? 0 : 1))
                return false;

            var expected = ToDword(ThemeManager.ParseHex(s.Accent, Color.FromRgb(0x7C, 0x9C, 0xFF)));
            using var a = Registry.CurrentUser.OpenSubKey(AccentKey);
            return a?.GetValue("AccentColorMenu") is int actual &&
                   unchecked((uint)actual) == expected;
        }
        catch
        {
            return false;
        }
    }

    public static void RestartExplorer()
    {
        foreach (var p in Process.GetProcessesByName("explorer"))
        {
            try { p.Kill(); }
            catch { }
        }

        Thread.Sleep(900);
        if (Process.GetProcessesByName("explorer").Length == 0)
        {
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
        }
    }

    public static Dictionary<string, string> ClassicColors(int darkness, Color accent)
    {
        var t = Math.Clamp(darkness, 0, 100) / 100.0;
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, lr, lg, lb, dr, dg, db, fromAccent) in Classic)
        {
            if (fromAccent) continue;
            map[name] = Rgb(Lerp(lr, lg, lb, dr, dg, db, t));
        }

        var washed = ThemeManager.Mix(accent, Colors.White, 0.52);
        var sunk = ThemeManager.Mix(accent, Colors.Black, 0.58);

        map["ActiveTitle"] = Rgb(ThemeManager.Mix(washed, sunk, t));
        map["GradientActiveTitle"] = Rgb(ThemeManager.Mix(
            ThemeManager.Mix(accent, Colors.White, 0.68),
            ThemeManager.Mix(accent, Colors.Black, 0.42), t));
        map["Hilight"] = Rgb(accent);
        map["MenuHilight"] = Rgb(accent);
        map["HilightText"] = Rgb(ThemeManager.ContrastText(accent));
        map["HotTrackingColor"] = Rgb(ThemeManager.Mix(accent, Colors.Black, 0.18));

        return map;
    }

    private static (int R, int G, int B) Lerp(int lr, int lg, int lb, int dr, int dg, int db, double t) =>
        ((int)Math.Round(lr + (dr - lr) * t),
         (int)Math.Round(lg + (dg - lg) * t),
         (int)Math.Round(lb + (db - lb) * t));

    private static string Rgb((int R, int G, int B) c) =>
        $"{Math.Clamp(c.R, 0, 255)} {Math.Clamp(c.G, 0, 255)} {Math.Clamp(c.B, 0, 255)}";

    private static string Rgb(Color c) => $"{c.R} {c.G} {c.B}";

    private static uint ToDword(Color c) =>
        0xFF000000u | ((uint)c.B << 16) | ((uint)c.G << 8) | (uint)c.R;

    private static byte[] BuildPalette(Color accent, byte[]? original)
    {
        var sourceLength = original is { Length: > 0 } && original.Length % 4 == 0
            ? original.Length
            : 32;

        var entries = sourceLength / 4;
        var buffer = new byte[sourceLength];

        ReadOnlySpan<double> steps = stackalloc[] { 0.58, 0.38, 0.18, 0.0, -0.22, -0.42, -0.62 };

        for (var i = 0; i < entries; i++)
        {
            Color c;
            if (i < steps.Length)
            {
                var step = steps[i];
                c = step >= 0
                    ? ThemeManager.Mix(accent, Colors.White, step)
                    : ThemeManager.Mix(accent, Colors.Black, -step);
            }
            else if (original is not null && original.Length == sourceLength)
            {
                c = Color.FromRgb(original[i * 4], original[i * 4 + 1], original[i * 4 + 2]);
            }
            else
            {
                c = accent;
            }

            buffer[i * 4] = c.R;
            buffer[i * 4 + 1] = c.G;
            buffer[i * 4 + 2] = c.B;
            buffer[i * 4 + 3] = 0;
        }

        return buffer;
    }

    private static byte[]? OriginalPalette(AppSettings s)
    {
        var hit = s.Snapshot?.Values.FirstOrDefault(v =>
            v.Key.Equals(AccentKey, StringComparison.OrdinalIgnoreCase) &&
            v.Name == "AccentPalette" && v.Existed && v.Kind == "Binary");

        return hit is null || hit.Data.Length == 0 ? null : Convert.FromHexString(hit.Data);
    }

    private static RegistryValue ReadValue(string key, string name)
    {
        var v = new RegistryValue { Key = key, Name = name };

        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(key);
            if (k is null || !k.GetValueNames().Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                v.Kind = "Missing";
                v.Existed = false;
                return v;
            }

            var kind = k.GetValueKind(name);
            var raw = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

            v.Kind = kind.ToString();
            v.Existed = true;
            v.Data = kind switch
            {
                RegistryValueKind.DWord => unchecked((uint)Convert.ToInt32(raw, CultureInfo.InvariantCulture))
                    .ToString(CultureInfo.InvariantCulture),
                RegistryValueKind.Binary => Convert.ToHexString((byte[])(raw ?? Array.Empty<byte>()))
                    .ToLowerInvariant(),
                _ => raw as string ?? "",
            };
        }
        catch
        {
            v.Kind = "Missing";
            v.Existed = false;
        }

        return v;
    }

    private static void WriteValue(string key, string name, string kind, string data)
    {
        using var k = Registry.CurrentUser.CreateSubKey(key, writable: true);
        if (k is null) return;

        switch (kind)
        {
            case "DWord":
                k.SetValue(name, unchecked((int)uint.Parse(data, CultureInfo.InvariantCulture)),
                    RegistryValueKind.DWord);
                break;

            case "Binary":
                k.SetValue(name, Convert.FromHexString(data), RegistryValueKind.Binary);
                break;

            case "ExpandString":
                k.SetValue(name, data, RegistryValueKind.ExpandString);
                break;

            default:
                k.SetValue(name, data, RegistryValueKind.String);
                break;
        }
    }

    private static void WriteDword(string key, string name, uint value) =>
        WriteValue(key, name, "DWord", value.ToString(CultureInfo.InvariantCulture));

    private static void WriteBinary(string key, string name, byte[] bytes) =>
        WriteValue(key, name, "Binary", Convert.ToHexString(bytes).ToLowerInvariant());

    private static void WriteString(string key, string name, string value) =>
        WriteValue(key, name, "String", value);
}
