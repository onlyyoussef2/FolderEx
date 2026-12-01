using System.Runtime.InteropServices;
using System.Text;

namespace FolderEx.Services;

public static class Win32
{
    public static readonly IntPtr HWND_BROADCAST = new(0xFFFF);

    public const uint WM_SETTINGCHANGE = 0x001A;
    public const uint WM_SYSCOLORCHANGE = 0x0015;

    public const uint SMTO_NORMAL = 0x0000;
    public const uint SMTO_ABORTIFHUNG = 0x0002;

    private const int SM_CXSCREEN = 0;
    private const int SM_CYSCREEN = 1;

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    public static void BroadcastSettingChange(string? parameter)
    {
        try
        {
            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero,
                parameter, SMTO_ABORTIFHUNG, 4000, out _);
        }
        catch
        {
        }
    }

    public static void BroadcastSystemColors()
    {
        try
        {
            SendMessageTimeout(HWND_BROADCAST, WM_SYSCOLORCHANGE, IntPtr.Zero,
                null, SMTO_ABORTIFHUNG, 4000, out _);
        }
        catch { }
    }

    public static (int Width, int Height) PrimaryScreenPixels() =>
        (GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN));

    public static void RoundCorners(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        try
        {
            var pref = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
        }
        catch { }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint msg, IntPtr wParam, string? lParam,
        uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private const uint SPI_SETDESKWALLPAPER = 0x0014;
    private const uint SPI_GETDESKWALLPAPER = 0x0073;
    private const uint SPIF_UPDATEINIFILE = 0x01;
    private const uint SPIF_SENDWININICHANGE = 0x02;

    public static void SetWallpaper(string path)
    {
        SPI_SET(SPI_SETDESKWALLPAPER, 0, path ?? "", SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
    }

    public static string GetWallpaper()
    {
        var buf = new StringBuilder(1024);
        return SPI_GET(SPI_GETDESKWALLPAPER, (uint)buf.Capacity, buf, 0)
            ? buf.ToString()
            : "";
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW",
               CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SPI_SET(uint uiAction, uint uiParam,
        [MarshalAs(UnmanagedType.LPWStr)] string pvParam, uint fWinIni);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW",
               CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SPI_GET(uint uiAction, uint uiParam,
        StringBuilder pvParam, uint fWinIni);
}
