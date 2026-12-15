using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using SiegeThrowback.Models;

namespace SiegeThrowback.Core;

public sealed class ConfigurationManager : ObservableObject
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly SettingsManager _settingsManager;
    private string _selectedProfileName = "Default";

    public string ConfigurationsDirectory { get; }
    public ObservableCollection<string> AvailableProfiles { get; } = new();

    public string SelectedProfileName
    {
        get => _selectedProfileName;
        set => SetField(ref _selectedProfileName, value);
    }

    public ConfigurationManager(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
        ConfigurationsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configurations");
        Directory.CreateDirectory(ConfigurationsDirectory);
    }

    public void EnsureDefaultConfiguration()
    {
        string defaultPath = GetProfilePath("Default");
        if (!File.Exists(defaultPath))
        {
            var cfg = new Configuration
            {
                ProfileName = "Default",
                Description = "Default SiegeThrowback configuration profile"
            };
            SaveConfiguration(cfg);
        }
        RefreshProfileList();
        LoadConfiguration("Default");
    }

    public void RefreshProfileList()
    {
        AvailableProfiles.Clear();
        if (!Directory.Exists(ConfigurationsDirectory)) return;

        foreach (string file in Directory.GetFiles(ConfigurationsDirectory, "*.json").OrderBy(f => f))
        {
            AvailableProfiles.Add(Path.GetFileNameWithoutExtension(file));
        }
    }

    public Configuration CreateConfiguration(string profileName, string description = "")
    {
        string safeName = SanitizeName(profileName);
        var cfg = new Configuration
        {
            ProfileName = safeName,
            Description = string.IsNullOrWhiteSpace(description) ? $"Profile {safeName}" : description,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        SaveConfiguration(cfg);
        RefreshProfileList();
        LoadConfiguration(safeName);
        return cfg;
    }

    public void SaveConfiguration(Configuration? config = null)
    {
        var target = config ?? _settingsManager.ActiveConfiguration;
        target.UpdatedAtUtc = DateTime.UtcNow;
        string path = GetProfilePath(target.ProfileName);
        string json = JsonSerializer.Serialize(target, JsonOptions);
        File.WriteAllText(path, json);
        RefreshProfileList();
    }

    public bool LoadConfiguration(string profileName)
    {
        string path = GetProfilePath(profileName);
        if (!File.Exists(path)) return false;

        string json = File.ReadAllText(path);
        var loaded = JsonSerializer.Deserialize<Configuration>(json, JsonOptions);
        if (loaded is null) return false;

        _settingsManager.ActiveConfiguration = loaded;
        SelectedProfileName = loaded.ProfileName;
        return true;
    }

    public bool DeleteConfiguration(string profileName)
    {
        if (string.Equals(profileName, "Default", StringComparison.OrdinalIgnoreCase))
            return false;

        string path = GetProfilePath(profileName);
        if (!File.Exists(path)) return false;

        File.Delete(path);
        RefreshProfileList();
        LoadConfiguration("Default");
        return true;
    }

    public bool RenameConfiguration(string oldName, string newName)
    {
        string cleanNew = SanitizeName(newName);
        string oldPath = GetProfilePath(oldName);
        string newPath = GetProfilePath(cleanNew);

        if (!File.Exists(oldPath) || File.Exists(newPath)) return false;

        string json = File.ReadAllText(oldPath);
        var cfg = JsonSerializer.Deserialize<Configuration>(json, JsonOptions);
        if (cfg is null) return false;

        cfg.ProfileName = cleanNew;
        cfg.UpdatedAtUtc = DateTime.UtcNow;
        File.WriteAllText(newPath, JsonSerializer.Serialize(cfg, JsonOptions));
        File.Delete(oldPath);

        RefreshProfileList();
        LoadConfiguration(cleanNew);
        return true;
    }

    public bool DuplicateConfiguration(string sourceName, string duplicateName)
    {
        string cleanDup = SanitizeName(duplicateName);
        string srcPath = GetProfilePath(sourceName);
        string dstPath = GetProfilePath(cleanDup);

        if (!File.Exists(srcPath) || File.Exists(dstPath)) return false;

        string json = File.ReadAllText(srcPath);
        var cfg = JsonSerializer.Deserialize<Configuration>(json, JsonOptions);
        if (cfg is null) return false;

        cfg.ProfileName = cleanDup;
        cfg.CreatedAtUtc = DateTime.UtcNow;
        cfg.UpdatedAtUtc = DateTime.UtcNow;
        File.WriteAllText(dstPath, JsonSerializer.Serialize(cfg, JsonOptions));

        RefreshProfileList();
        LoadConfiguration(cleanDup);
        return true;
    }

    public string ExportToJsonString() =>
        JsonSerializer.Serialize(_settingsManager.ActiveConfiguration, JsonOptions);

    public bool ImportFromJsonFile(string filePath)
    {
        if (!File.Exists(filePath)) return false;
        string json = File.ReadAllText(filePath);
        var imported = JsonSerializer.Deserialize<Configuration>(json, JsonOptions);
        if (imported is null) return false;

        imported.ProfileName = SanitizeName(imported.ProfileName);
        SaveConfiguration(imported);
        LoadConfiguration(imported.ProfileName);
        return true;
    }

    public void ExportToJsonFile(string filePath)
    {
        string json = ExportToJsonString();
        File.WriteAllText(filePath, json);
    }

    private string GetProfilePath(string profileName) =>
        Path.Combine(ConfigurationsDirectory, $"{SanitizeName(profileName)}.json");

    private static string SanitizeName(string name)
    {
        string trimmed = string.IsNullOrWhiteSpace(name) ? "Profile" : name.Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            trimmed = trimmed.Replace(c, '_');
        }
        return trimmed;
    }
}
