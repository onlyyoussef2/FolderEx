namespace FolderEx.Theming;

public sealed class RegistrySnapshot
{
    public List<RegistryValue> Values { get; set; } = new();

    public string Wallpaper { get; set; } = "";

    public bool WallpaperExisted { get; set; }

    public DateTimeOffset TakenAt { get; set; } = DateTimeOffset.Now;
}

public sealed class RegistryValue
{
    public string Key { get; set; } = "";

    public string Name { get; set; } = "";

    public string Kind { get; set; } = "DWord";

    public string Data { get; set; } = "";

    public bool Existed { get; set; }
}
