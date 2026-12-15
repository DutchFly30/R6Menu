using System.Text.Json.Serialization;
using System.Windows.Input;

namespace SiegeThrowback.Models;

public enum HotkeyActivationMode
{
    Toggle,
    Hold,
    AlwaysOn
}

public sealed class Hotkey : ObservableObject
{
    private string _actionName = string.Empty;
    private Key _key = Key.None;
    private MouseButton? _mouseButton;
    private HotkeyActivationMode _mode = HotkeyActivationMode.Toggle;
    private bool _isToggledOn;

    public string ActionName
    {
        get => _actionName;
        set => SetField(ref _actionName, value);
    }

    public Key Key
    {
        get => _key;
        set
        {
            if (SetField(ref _key, value) && value != Key.None)
            {
                _mouseButton = null;
                OnPropertyChanged(nameof(MouseButton));
            }
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    public MouseButton? MouseButton
    {
        get => _mouseButton;
        set
        {
            if (SetField(ref _mouseButton, value) && value.HasValue)
            {
                _key = Key.None;
                OnPropertyChanged(nameof(Key));
            }
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    public HotkeyActivationMode Mode
    {
        get => _mode;
        set => SetField(ref _mode, value);
    }

    public bool IsToggledOn
    {
        get => _isToggledOn;
        set => SetField(ref _isToggledOn, value);
    }

    [JsonIgnore]
    public string DisplayName
    {
        get
        {
            if (MouseButton.HasValue)
            {
                return MouseButton.Value switch
                {
                    System.Windows.Input.MouseButton.Left => "Mouse1 (LMB)",
                    System.Windows.Input.MouseButton.Right => "Mouse2 (RMB)",
                    System.Windows.Input.MouseButton.Middle => "Mouse3 (MMB)",
                    System.Windows.Input.MouseButton.XButton1 => "Mouse4 (Side 1)",
                    System.Windows.Input.MouseButton.XButton2 => "Mouse5 (Side 2)",
                    _ => MouseButton.Value.ToString()
                };
            }
            return Key == Key.None ? "Unbound" : Key.ToString();
        }
    }
}
