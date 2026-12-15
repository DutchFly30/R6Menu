using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class GlowSettings : ObservableObject
{
    private bool _enabled;
    private float _glowRed = 0.85f;
    private float _glowGreen = 0.15f;
    private float _glowBlue = 0.22f;
    private float _glowAlpha = 0.85f;
    private float _glowDistance = 120.0f;

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }

    public float GlowRed
    {
        get => _glowRed;
        set
        {
            if (SetField(ref _glowRed, value))
                PrimaryGlowColor.R = (byte)Math.Clamp(Math.Round(value * 255f), 0, 255);
        }
    }

    public float GlowGreen
    {
        get => _glowGreen;
        set
        {
            if (SetField(ref _glowGreen, value))
                PrimaryGlowColor.G = (byte)Math.Clamp(Math.Round(value * 255f), 0, 255);
        }
    }

    public float GlowBlue
    {
        get => _glowBlue;
        set
        {
            if (SetField(ref _glowBlue, value))
                PrimaryGlowColor.B = (byte)Math.Clamp(Math.Round(value * 255f), 0, 255);
        }
    }

    public float GlowAlpha
    {
        get => _glowAlpha;
        set
        {
            if (SetField(ref _glowAlpha, value))
                PrimaryGlowColor.A = (byte)Math.Clamp(Math.Round(value * 255f), 0, 255);
        }
    }

    public float GlowDistance { get => _glowDistance; set => SetField(ref _glowDistance, value); }

    public ColorSettings PrimaryGlowColor { get; set; } = new("Primary Glow", 217, 38, 56, 217);
    public ColorSettings EnemyGlowColor { get; set; } = new("Enemy Glow", 217, 38, 56, 230);
    public ColorSettings FriendlyGlowColor { get; set; } = new("Friendly Glow", 46, 204, 113, 210);

    public void SyncFloatChannelsFromColor()
    {
        _glowRed = PrimaryGlowColor.R / 255f;
        _glowGreen = PrimaryGlowColor.G / 255f;
        _glowBlue = PrimaryGlowColor.B / 255f;
        _glowAlpha = PrimaryGlowColor.A / 255f;
        OnPropertyChanged(nameof(GlowRed));
        OnPropertyChanged(nameof(GlowGreen));
        OnPropertyChanged(nameof(GlowBlue));
        OnPropertyChanged(nameof(GlowAlpha));
    }

    public void ResetToDefaults()
    {
        Enabled = false;
        PrimaryGlowColor.SetRgba(217, 38, 56, 217);
        SyncFloatChannelsFromColor();
        GlowDistance = 120.0f;
        EnemyGlowColor.SetRgba(217, 38, 56, 230);
        FriendlyGlowColor.SetRgba(46, 204, 113, 210);
    }
}
