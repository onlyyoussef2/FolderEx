using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using FolderEx.Core;
using FolderEx.Desktop;
using FolderEx.Effects;
using FolderEx.Services;
using FolderEx.Theming;
using Microsoft.Win32;

namespace FolderEx;

public partial class MainWindow : Window
{
    private readonly AppSettings _s;
    private bool _suspend;
    private bool _dirty;

    public MainWindow()
    {
        InitializeComponent();
        _s = App.Settings;
        AccentList.ItemsSource = ThemeManager.AccentOptions();
        ThemeManager.Changed += OnThemeChanged;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Win32.RoundCorners(new WindowInteropHelper(this).Handle);

        if (Environment.OSVersion.Version.Build < 22000)
        {
            ChipMica.IsEnabled = false;
            ChipMica.ToolTip = "Mica needs Windows 11 — use Acrylic or Clear here";
            if (_s.EffectType == 2) _s.EffectType = 1;
        }

        RestoreWindowBounds();
        SyncControls();
        UpdateReadouts();
        UpdateEffectStatus(refresh: true);

        _dirty = false;
        UpdateSyncState();

        SetStatus(SystemTheme.IsInSync(_s)
            ? "Windows already holds this theme."
            : "Nothing has been written yet — press Apply to theme File Explorer.");
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        ThemeManager.Changed -= OnThemeChanged;
        _s.WindowWidth = RestoreBounds.Width;
        _s.WindowHeight = RestoreBounds.Height;
        _s.WindowX = RestoreBounds.X;
        _s.WindowY = RestoreBounds.Y;
        _s.WindowState = WindowState.ToString();
        SettingsService.Save(_s);
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        var maximized = WindowState == WindowState.Maximized;
        Root.Margin = maximized ? new Thickness(8) : new Thickness(0);
        if (IsLoaded)
        {
            MaxButton.Content = maximized ? "\uE923" : "\uE922";
            MaxButton.ToolTip = maximized ? "Restore" : "Maximize";
        }
    }

    private void RestoreWindowBounds()
    {
        try
        {
            var w = Math.Max(940, _s.WindowWidth);
            var h = Math.Max(640, _s.WindowHeight);

            var x = _s.WindowX;
            var y = _s.WindowY;
            var onScreen = !double.IsNaN(x) && !double.IsNaN(y) &&
                           SystemParameters.WorkArea.IntersectsWith(new Rect(x, y, w, h));

            if (onScreen) { Left = x; Top = y; Width = w; Height = h; }
            else
            {
                Left = (SystemParameters.WorkArea.Width - w) / 2;
                Top = (SystemParameters.WorkArea.Height - h) / 2;
                Width = w;
                Height = h;
            }

            if (Enum.TryParse<WindowState>(_s.WindowState, out var ws) && ws != WindowState.Minimized)
                WindowState = ws;
        }
        catch
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Max_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void SyncControls()
    {
        _suspend = true;

        ChipLight.IsChecked = _s.Preset == ThemePreset.Light;
        ChipDark.IsChecked = _s.Preset == ThemePreset.Dark;
        ChipMidnight.IsChecked = _s.Preset == ThemePreset.Midnight;
        ChipCustom.IsChecked = _s.Preset == ThemePreset.Custom;

        DarknessSlider.Value = _s.ClampDarkness();
        DarknessValue.Text = $"{_s.ClampDarkness()}%";

        StrengthSlider.Value = _s.ClampStrength();
        StrengthValue.Text = $"{_s.ClampStrength()}%";
        BlurSlider.Value = _s.ClampBlur();
        BlurValue.Text = $"{_s.ClampBlur()} px";

        AccentBox.Text = _s.Accent.TrimStart('#');
        SyncAccentChips();

        EffectToggle.IsChecked = _s.EffectEnabled;
        EffectPanel.IsEnabled = _s.EffectEnabled;
        ChipBlur.IsChecked = _s.EffectType == 0;
        ChipAcrylic.IsChecked = _s.EffectType == 1;
        ChipMica.IsChecked = _s.EffectType == 2;
        ChipClear.IsChecked = _s.EffectType == 3;
        EffectAddr.IsChecked = _s.EffectClearAddress;
        EffectBar.IsChecked = _s.EffectClearBarBg;
        EffectLine.IsChecked = _s.EffectShowLine;
        EffectBorder.IsChecked = _s.EffectSmallBorder;
        EffectRibbon.IsChecked = _s.EffectDarkRibbon;

        _suspend = false;
        RefreshWallpaperPreview();
    }

    private void SyncAccentChips()
    {
        var current = _s.Accent.TrimStart('#');
        foreach (var child in AccentList.Items)
            if (child is AccentOption option)
                option.IsChecked = option.Hex.TrimStart('#')
                    .Equals(current, StringComparison.OrdinalIgnoreCase);
    }

    private void Reflow()
    {
        ThemeManager.Apply(_s);
        SettingsService.Save(_s);
    }

    private void MarkChanged()
    {
        _dirty = true;
        UpdateSyncState();
    }

    private void Preset_Checked(object sender, RoutedEventArgs e)
    {
        if (_suspend) return;
        if (sender is not RadioButton { IsChecked: true } rb) return;

        _s.ApplyPreset(rb.Content?.ToString() ?? "");
        MarkChanged();
        Reflow();
        SyncControls();
    }

    private void Darkness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        DarknessValue.Text = $"{(int)Math.Round(e.NewValue)}%";
        if (_suspend) return;

        _s.Darkness = (int)Math.Round(e.NewValue);
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void Strength_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        StrengthValue.Text = $"{(int)Math.Round(e.NewValue)}%";
        if (_suspend) return;

        _s.Strength = (int)Math.Round(e.NewValue);
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void Blur_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        BlurValue.Text = $"{(int)Math.Round(e.NewValue)} px";
        if (_suspend) return;

        _s.Blur = (int)Math.Round(e.NewValue);
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void Accent_Checked(object sender, RoutedEventArgs e)
    {
        if (_suspend) return;
        if (sender is not RadioButton { IsChecked: true } rb || rb.DataContext is not AccentOption option)
            return;

        _s.Accent = option.Hex;
        _suspend = true;
        AccentBox.Text = option.Hex.TrimStart('#');
        AccentHint.Text = "";
        _suspend = false;

        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void AccentBox_Changed(object sender, TextChangedEventArgs e)
    {
        if (_suspend) return;
        var raw = AccentBox.Text.Trim().TrimStart('#');
        if (raw.Length is not (3 or 6)) return;

        var parsed = ThemeManager.ParseHex(raw, System.Windows.Media.Colors.Transparent);
        if (parsed.A == 0)
        {
            AccentHint.Text = "needs 6 hex digits";
            return;
        }

        AccentHint.Text = "";
        _s.Accent = ThemeManager.ToHex(parsed);
        _s.MarkCustom();
        FollowCustom();
        SyncAccentChips();
        MarkChanged();
        Reflow();
    }

    private void AccentBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
        {
            _suspend = true;
            AccentBox.Text = _s.Accent.TrimStart('#');
            AccentHint.Text = "";
            _suspend = false;
            e.Handled = true;
        }
    }

    private void FollowCustom()
    {
        if (_suspend) return;
        _suspend = true;
        ChipLight.IsChecked = false;
        ChipDark.IsChecked = false;
        ChipMidnight.IsChecked = false;
        ChipCustom.IsChecked = true;
        _suspend = false;
    }

    private void Effect_Toggle(object sender, RoutedEventArgs e)
    {
        if (_suspend) return;

        _s.EffectEnabled = EffectToggle.IsChecked == true;
        EffectPanel.IsEnabled = _s.EffectEnabled;
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
        UpdateEffectStatus(refresh: true);
    }

    private void EffectType_Checked(object sender, RoutedEventArgs e)
    {
        if (_suspend) return;
        if (sender is not RadioButton { IsChecked: true } rb) return;

        _s.EffectType = rb.Content?.ToString() switch
        {
            "Blur" => 0,
            "Acrylic" => 1,
            "Mica" => 2,
            _ => 3,
        };
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void EffectFlag_Changed(object sender, RoutedEventArgs e)
    {
        if (_suspend) return;
        if (sender is not CheckBox cb) return;

        var on = cb.IsChecked == true;
        switch (cb.Tag as string)
        {
            case "addr": _s.EffectClearAddress = on; break;
            case "bar": _s.EffectClearBarBg = on; break;
            case "line": _s.EffectShowLine = on; break;
            case "border": _s.EffectSmallBorder = on; break;
            case "ribbon": _s.EffectDarkRibbon = on; break;
        }

        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void UpdateEffectStatus(bool refresh = false)
    {
        if (!BlurEngine.IsAvailable)
        {
            EffectStatus.Text = "engine missing — ExplorerBlurMica.dll must sit next to this exe";
            return;
        }

        if (!BlurEngine.IsRegistered())
        {
            EffectStatus.Text = "not installed — Windows untouched";
            return;
        }

        EffectStatus.Text = BlurEngine.IsLoadedInExplorer(refresh)
            ? "installed · loaded in Explorer"
            : "installed · not loaded yet — open a folder window or restart Explorer";
    }

    private void ChooseImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Choose a desktop image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif;*.tif;*.tiff|All files|*.*",
        };

        var anchor = File.Exists(_s.ImageSource) ? _s.ImageSource : _s.ImagePath;
        if (File.Exists(anchor))
            dlg.InitialDirectory = Path.GetDirectoryName(anchor);

        if (dlg.ShowDialog(this) != true) return;

        _s.ImageSource = dlg.FileName;
        _s.ImagePath = "";
        _s.MarkCustom();
        FollowCustom();
        MarkChanged();
        Reflow();
    }

    private void ClearImage_Click(object sender, RoutedEventArgs e)
    {
        _s.ImageSource = "";
        _s.ImagePath = "";
        MarkChanged();
        Reflow();
        SetStatus("Image dropped. Press Apply to put the wallpaper Windows had back.");
    }

    private void RefreshWallpaperPreview()
    {
        var frame = Wallpaper.Preview(_s);

        if (frame is null)
        {
            WallpaperThumb.Source = null;
            WallpaperThumb.Effect = null;
            WallpaperDim.Opacity = 0;
            WallpaperEmpty.Visibility = Visibility.Visible;
            ImageHint.Text = "";
            ClearImageButton.IsEnabled = false;
            return;
        }

        WallpaperThumb.Source = frame;
        WallpaperThumb.Effect = _s.ClampBlur() > 0
            ? new BlurEffect { Radius = _s.ClampBlur(), RenderingBias = RenderingBias.Quality }
            : null;
        WallpaperDim.Opacity = _s.ClampStrength() / 100.0;
        WallpaperEmpty.Visibility = Visibility.Collapsed;
        ClearImageButton.IsEnabled = true;

        var name = File.Exists(_s.ImageSource) ? _s.ImageSource : _s.ImagePath;
        ImageHint.Text =
            $"{Path.GetFileName(name)}  ·  dim {_s.ClampStrength()}%  ·  blur {_s.ClampBlur()} px";
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Cursor = Cursors.Wait;
            ApplyButton.IsEnabled = false;

            SystemTheme.Apply(_s);

            var wasRegistered = BlurEngine.IsRegistered();
            var effectChanged = false;

            if (_s.EffectEnabled)
            {
                if (!BlurEngine.IsAvailable)
                    throw new FileNotFoundException(
                        "ExplorerBlurMica.dll is missing next to this exe.", BlurEngine.DllPath);

                BlurEngine.WriteConfig(_s);
                BlurEngine.Register();
                effectChanged = !wasRegistered;
            }
            else if (wasRegistered)
            {
                BlurEngine.Unregister();
                BlurEngine.DeleteConfig();
                effectChanged = true;
            }

            if (File.Exists(_s.ImageSource))
                _s.ImagePath = Wallpaper.Bake(_s);

            if (File.Exists(_s.ImagePath))
                Wallpaper.Set(_s.ImagePath);
            else if (_s.Snapshot is not null)
                Wallpaper.Restore(_s.Snapshot);

            _dirty = false;
            SettingsService.Save(_s);
            UpdateSyncState();
            UpdateEffectStatus(refresh: true);

            var wall = File.Exists(_s.ImagePath) ? "  ·  wallpaper set" : "";
            var fx = effectChanged
                ? _s.EffectEnabled
                    ? "  ·  transparency installed — restart Explorer to load it"
                    : "  ·  transparency removed"
                : "";
            var save = SettingsService.LastError is { } err ? $"  ·  settings not saved ({err})" : "";
            SetStatus($"Applied — {(_s.IsDark ? "dark" : "light")} · darkness {_s.ClampDarkness()}% · accent {_s.Accent}{wall}{fx}{save}");
        }
        catch (Exception ex)
        {
            SetStatus($"Apply failed: {ex.Message}");
        }
        finally
        {
            ApplyButton.IsEnabled = true;
            Cursor = Cursors.Arrow;
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (_s.Snapshot is null)
        {
            SetStatus("Nothing to undo — this tool has not written to Windows yet.");
            return;
        }

        try
        {
            Cursor = Cursors.Wait;
            Wallpaper.Restore(_s.Snapshot);
            var clean = SystemTheme.Reset(_s);

            var hadEffect = BlurEngine.IsRegistered();
            if (hadEffect)
            {
                BlurEngine.Unregister();
                BlurEngine.DeleteConfig();
                _s.EffectEnabled = false;
            }

            _dirty = false;
            SettingsService.Save(_s);
            SyncControls();
            UpdateSyncState();
            UpdateEffectStatus(refresh: true);

            var fx = hadEffect ? " Transparency engine uninstalled." : "";
            SetStatus((clean
                ? "Windows restored — every value is back the way it was before this tool touched it."
                : "Some values could not be written back; the snapshot is kept so you can run Reset again.") + fx + (SettingsService.LastError is { } err ? $"  ·  settings not saved ({err})" : ""));
        }
        catch (Exception ex)
        {
            SetStatus($"Reset failed: {ex.Message}");
        }
        finally
        {
            Cursor = Cursors.Arrow;
        }
    }

    private void RestartExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
                "Restarting File Explorer closes every open folder window. Continue?",
                "Restart Explorer",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            SystemTheme.RestartExplorer();
            SetStatus("Explorer restarted — the new colours should be showing.");
        }
        catch (Exception ex)
        {
            SetStatus($"Could not restart Explorer: {ex.Message}");
        }
    }

    private void OnThemeChanged(AppSettings settings)
    {
        if (!IsLoaded) return;
        UpdateReadouts();
        UpdateSyncState();
    }

    private void UpdateReadouts()
    {
        var dark = _s.IsDark;

        ModeText.Text = dark ? "dark mode" : "light mode";
        ModeHint.Text = dark
            ? "Windows is in dark mode — AppsUseLightTheme and SystemUsesLightTheme are both 0."
            : "Windows is in light mode — AppsUseLightTheme and SystemUsesLightTheme are both 1.";

        PreviewMode.Text = dark ? "dark" : "light";
        PreviewCaption.Text = $"File Explorer · {(dark ? "dark" : "light")} · {_s.ClampDarkness()}%";

        UpdateEffectStatus();
        RefreshWallpaperPreview();
    }

    private void UpdateSyncState()
    {
        var inSync = !_dirty && SystemTheme.IsInSync(_s);
        SyncDot.Opacity = inSync ? 1.0 : 0.45;
        SyncText.Text = inSync
            ? "applied · in sync"
            : _dirty ? "changes pending" : "not applied yet";
    }

    private void SetStatus(string text) => StatusText.Text = text;
}
