using System.ComponentModel;

namespace FolderEx.Core;

public sealed class AccentOption : INotifyPropertyChanged
{
    private bool _isChecked;

    public string Hex { get; init; } = "#7C9CFF";

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
