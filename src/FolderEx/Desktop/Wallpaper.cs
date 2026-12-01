using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using FolderEx.Services;
using FolderEx.Theming;

namespace FolderEx.Desktop;

public static class Wallpaper
{
    public static string Bake(AppSettings s)
    {
        var source = s.ImageSource;
        if (!File.Exists(source))
        {
            return File.Exists(s.ImagePath) ? s.ImagePath : "";
        }

        var (w, h) = Win32.PrimaryScreenPixels();
        if (w <= 0 || h <= 0) (w, h) = (1920, 1080);

        var frame = LoadFrame(source);
        if (frame is null) return File.Exists(s.ImagePath) ? s.ImagePath : "";

        var image = new Image { Source = frame, Stretch = Stretch.UniformToFill };

        var blur = s.ClampBlur();
        if (blur > 0)
            image.Effect = new BlurEffect { Radius = blur, RenderingBias = RenderingBias.Quality };

        var surface = new Grid();
        surface.Children.Add(image);

        var dim = s.ClampStrength() / 100.0;
        if (dim > 0)
        {
            surface.Children.Add(new Rectangle
            {
                Fill = Brushes.Black,
                Opacity = dim,
            });
        }

        var host = new Border { Width = w, Height = h, Child = surface };
        host.Measure(new Size(w, h));
        host.Arrange(new Rect(0, 0, w, h));
        host.UpdateLayout();

        var pixels = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        pixels.Render(host);

        var encoder = new JpegBitmapEncoder { QualityLevel = 92 };
        encoder.Frames.Add(BitmapFrame.Create(pixels));

        var destination = System.IO.Path.Combine(SettingsService.WallpaperDirectory, "wallpaper.jpg");
        using (var stream = File.Create(destination))
            encoder.Save(stream);

        return destination;
    }

    public static void Set(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        Win32.SetWallpaper(path);
    }

    public static void Restore(RegistrySnapshot snapshot)
    {
        Win32.SetWallpaper(snapshot.WallpaperExisted ? snapshot.Wallpaper : "");
    }

    public static BitmapSource? Preview(AppSettings s)
    {
        var source = File.Exists(s.ImageSource) ? s.ImageSource
            : File.Exists(s.ImagePath) ? s.ImagePath
            : "";

        return string.IsNullOrEmpty(source) ? null : LoadFrame(source, maxWidth: 900);
    }

    private static BitmapFrame? LoadFrame(string source, int maxWidth = 0)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            if (maxWidth > 0) bitmap.DecodePixelWidth = maxWidth;
            bitmap.UriSource = new Uri(source, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return BitmapFrame.Create(bitmap);
        }
        catch
        {
            return null;
        }
    }
}
