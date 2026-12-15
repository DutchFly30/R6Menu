namespace SiegeThrowback.Models;

public sealed class Configuration : ObservableObject
{
    private string _profileName = "Default";
    private string _description = "Default SiegeThrowback profile";

    public string ProfileName
    {
        get => _profileName;
        set => SetField(ref _profileName, value);
    }

    public string Description
    {
        get => _description;
        set => SetField(ref _description, value);
    }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public MenuSettings Settings { get; set; } = new();
}
