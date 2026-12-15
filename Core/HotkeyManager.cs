using System.Collections.ObjectModel;
using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Core;

public sealed class HotkeyManager : ObservableObject
{
    public ObservableCollection<Hotkey> RegisteredHotkeys { get; } = new();

    public void Clear() => RegisteredHotkeys.Clear();

    public void Register(Hotkey hotkey)
    {
        if (!RegisteredHotkeys.Contains(hotkey))
        {
            RegisteredHotkeys.Add(hotkey);
        }
    }

    public IReadOnlyList<Hotkey> FindConflicts(Hotkey target)
    {
        if (target.Key == Key.None && !target.MouseButton.HasValue)
        {
            return Array.Empty<Hotkey>();
        }

        return RegisteredHotkeys
            .Where(h => !ReferenceEquals(h, target))
            .Where(h => (target.MouseButton.HasValue && h.MouseButton == target.MouseButton) ||
                        (target.Key != Key.None && h.Key == target.Key))
            .ToList();
    }

    public void AssignKey(Hotkey target, Key key)
    {
        if (key == Key.Escape)
        {
            target.Key = Key.None;
            target.MouseButton = null;
            return;
        }
        target.Key = key;
    }

    public void AssignMouseButton(Hotkey target, MouseButton button)
    {
        target.MouseButton = button;
    }

    public void ProcessKeyDown(Key key)
    {
        foreach (var hk in RegisteredHotkeys.Where(h => h.Key == key))
        {
            if (hk.Mode == HotkeyActivationMode.Toggle)
            {
                hk.IsToggledOn = !hk.IsToggledOn;
            }
            else if (hk.Mode == HotkeyActivationMode.Hold)
            {
                hk.IsToggledOn = true;
            }
        }
    }

    public void ProcessKeyUp(Key key)
    {
        foreach (var hk in RegisteredHotkeys.Where(h => h.Key == key && h.Mode == HotkeyActivationMode.Hold))
        {
            hk.IsToggledOn = false;
        }
    }
}
