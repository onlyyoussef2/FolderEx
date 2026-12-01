using System.Diagnostics;
using System.Text;
using FolderEx.Theming;
using Microsoft.Win32;

namespace FolderEx.Effects;

public static class BlurEngine
{
    private const string Clsid = "{B44BD3C8-E597-4E08-AE43-246CE24698E7}";

    private const string FolderExtensionsPath =
        @"Software\Classes\Drive\shellex\FolderExtensions\" + Clsid;

    private const string ClsidPath = @"Software\Classes\CLSID\" + Clsid;

    private const string ApprovedPath =
        @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Approved";

    public static string EngineDirectory => AppContext.BaseDirectory;

    public static string DllPath => Path.Combine(EngineDirectory, "ExplorerBlurMica.dll");

    public static string ConfigPath => Path.Combine(EngineDirectory, "config.ini");

    public static bool IsAvailable => File.Exists(DllPath);

    public static bool IsRegistered()
    {
        try
        {
            using var ext = Registry.CurrentUser.OpenSubKey(FolderExtensionsPath);
            if (ext is null) return false;

            using var clsid = Registry.CurrentUser.OpenSubKey(ClsidPath);
            using var server = clsid?.OpenSubKey("InProcServer32");
            var path = server?.GetValue(null) as string;
            return !string.IsNullOrEmpty(path) &&
                   path.Equals(DllPath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static void Register()
    {
        if (!IsAvailable)
            throw new FileNotFoundException("ExplorerBlurMica.dll is missing next to this exe.", DllPath);

        using (var ext = Registry.CurrentUser.CreateSubKey(FolderExtensionsPath))
        {
            ext?.SetValue(null, "ExplorerBlurMica Folder Extension");
            ext?.SetValue("DriveMask", 255, RegistryValueKind.DWord);
        }

        using (var clsid = Registry.CurrentUser.CreateSubKey(ClsidPath))
        {
            clsid?.SetValue(null, "ExplorerBlurMica BHO");
        }

        using (var server = Registry.CurrentUser.CreateSubKey(ClsidPath + @"\InProcServer32"))
        {
            server?.SetValue(null, DllPath, RegistryValueKind.String);
            server?.SetValue("ThreadingModel", "Apartment", RegistryValueKind.String);
        }

        using (var approved = Registry.CurrentUser.CreateSubKey(ApprovedPath))
        {
            approved?.SetValue(Clsid, "ExplorerBlurMica", RegistryValueKind.String);
        }
    }

    public static void Unregister()
    {
        try
        {
            var ours = false;
            using (var clsid = Registry.CurrentUser.OpenSubKey(ClsidPath))
            using (var server = clsid?.OpenSubKey("InProcServer32"))
            {
                var path = server?.GetValue(null) as string;
                ours = path is not null && path.Equals(DllPath, StringComparison.OrdinalIgnoreCase);
            }

            Registry.CurrentUser.DeleteSubKeyTree(FolderExtensionsPath, false);

            if (ours)
                Registry.CurrentUser.DeleteSubKeyTree(ClsidPath, false);

            using (var approved = Registry.CurrentUser.OpenSubKey(ApprovedPath, writable: true))
            {
                if (ours)
                    approved?.DeleteValue(Clsid, false);
            }
        }
        catch
        {
        }
    }

    public static void DeleteConfig()
    {
        try
        {
            if (File.Exists(ConfigPath)) File.Delete(ConfigPath);
        }
        catch
        {
        }
    }

    private static DateTime _loadedAt = DateTime.MinValue;
    private static bool _loaded;

    public static bool IsLoadedInExplorer(bool refresh = false)
    {
        if (!refresh && (DateTime.UtcNow - _loadedAt).TotalSeconds < 3) return _loaded;

        _loadedAt = DateTime.UtcNow;
        _loaded = false;

        foreach (var p in Process.GetProcessesByName("explorer"))
        {
            try
            {
                foreach (ProcessModule m in p.Modules)
                {
                    if (m.ModuleName.Contains("ExplorerBlurMica", StringComparison.OrdinalIgnoreCase))
                    {
                        _loaded = true;
                        return true;
                    }
                }
            }
            catch
            {
            }
        }

        return false;
    }

    public static void WriteConfig(AppSettings s)
    {
        var alpha = (int)Math.Round(255 * s.ClampStrength() / 100.0);
        var (lr, lg, lb) = LightBlend(s);
        var (dr, dg, db) = DarkBlend(s);

        var sb = new StringBuilder();
        sb.AppendLine("[config]");
        sb.AppendLine($"effect={Math.Clamp(s.EffectType, 0, 3)}");
        sb.AppendLine($"smallBorder={(s.EffectSmallBorder ? "true" : "false")}");
        sb.AppendLine($"showLine={(s.EffectShowLine ? "true" : "false")}");
        sb.AppendLine($"darkRibbon={(s.EffectDarkRibbon ? "true" : "false")}");
        sb.AppendLine($"clearAddress={(s.EffectClearAddress ? "true" : "false")}");
        sb.AppendLine($"clearBarBg={(s.EffectClearBarBg ? "true" : "false")}");
        sb.AppendLine("[light]");
        sb.AppendLine($"r={lr}");
        sb.AppendLine($"g={lg}");
        sb.AppendLine($"b={lb}");
        sb.AppendLine($"a={alpha}");
        sb.AppendLine("[dark]");
        sb.AppendLine($"r={dr}");
        sb.AppendLine($"g={dg}");
        sb.AppendLine($"b={db}");
        sb.AppendLine($"a={alpha}");

        File.WriteAllText(ConfigPath, sb.ToString(), Encoding.ASCII);
    }

    private static (int r, int g, int b) LightBlend(AppSettings s)
    {
        var c = ThemeManager.ParseHex(s.Accent, System.Windows.Media.Colors.White);
        return (255 - (int)((255 - c.R) * 0.12),
                255 - (int)((255 - c.G) * 0.12),
                255 - (int)((255 - c.B) * 0.12));
    }

    private static (int r, int g, int b) DarkBlend(AppSettings s)
    {
        var c = ThemeManager.ParseHex(s.Accent, System.Windows.Media.Colors.Black);
        return ((int)(c.R * 0.18), (int)(c.G * 0.18), (int)(c.B * 0.18));
    }
}
