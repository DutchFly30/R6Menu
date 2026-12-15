using System.Runtime.InteropServices;
using System.Windows.Input;
using SiegeThrowback.Core;
using SiegeThrowback.Models;

namespace SiegeThrowback.Engine;

public sealed class GlobalInputService
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private readonly HashSet<int> _pressedVKeys = new();

    public event Action? MenuToggleRequested;

    public void Poll(HotkeyManager hotkeyManager, Hotkey menuHotkey)
    {
        bool menuDown = IsHotkeyPressed(menuHotkey);
        int menuVk = GetVirtualKey(menuHotkey);
        if (menuVk != 0)
        {
            if (menuDown && !_pressedVKeys.Contains(menuVk))
            {
                _pressedVKeys.Add(menuVk);
                MenuToggleRequested?.Invoke();
            }
            else if (!menuDown)
            {
                _pressedVKeys.Remove(menuVk);
            }
        }

        foreach (Hotkey hk in hotkeyManager.RegisteredHotkeys)
        {
            if (ReferenceEquals(hk, menuHotkey))
                continue;

            if (hk.Mode == HotkeyActivationMode.AlwaysOn)
            {
                hk.IsToggledOn = true;
                continue;
            }

            int vk = GetVirtualKey(hk);
            if (vk == 0)
            {
                hk.IsToggledOn = false;
                continue;
            }

            bool isDown = (GetAsyncKeyState(vk) & 0x8000) != 0;

            if (hk.Mode == HotkeyActivationMode.Hold)
            {
                hk.IsToggledOn = isDown;
            }
            else if (hk.Mode == HotkeyActivationMode.Toggle)
            {
                if (isDown && !_pressedVKeys.Contains(vk))
                {
                    _pressedVKeys.Add(vk);
                    hk.IsToggledOn = !hk.IsToggledOn;
                }
                else if (!isDown)
                {
                    _pressedVKeys.Remove(vk);
                }
            }
        }
    }

    public static bool IsHotkeyPressed(Hotkey hk)
    {
        if (hk.Mode == HotkeyActivationMode.AlwaysOn)
            return true;

        int vk = GetVirtualKey(hk);
        return vk != 0 && (GetAsyncKeyState(vk) & 0x8000) != 0;
    }

    public static int GetVirtualKey(Hotkey hk)
    {
        if (hk.MouseButton.HasValue)
        {
            return hk.MouseButton.Value switch
            {
                MouseButton.Left => 0x01,
                MouseButton.Right => 0x02,
                MouseButton.Middle => 0x04,
                MouseButton.XButton1 => 0x05,
                MouseButton.XButton2 => 0x06,
                _ => 0
            };
        }

        if (hk.Key != Key.None)
            return KeyInterop.VirtualKeyFromKey(hk.Key);

        return 0;
    }
}