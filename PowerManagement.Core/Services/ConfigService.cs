using System.Text.Json;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Core.Services;

public class ConfigService : IConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _configPath;
    private AppConfig _config;

    public AppConfig Config => _config;

    public event EventHandler? ConfigChanged;

    public ConfigService()
    {
        _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        _config = new AppConfig();
    }

    public async Task LoadAsync()
    {
        try
        {
            if (!File.Exists(_configPath))
            {
                _config = new AppConfig();
                return;
            }

            var json = await File.ReadAllTextAsync(_configPath);
            var loadedConfig = JsonSerializer.Deserialize<AppConfig>(json);

            if (loadedConfig != null)
            {
                _config = loadedConfig;
            }
            else
            {
                _config = new AppConfig();
            }
        }
        catch (Exception)
        {
            _config = new AppConfig();
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            var directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(_config, JsonOptions);
            await File.WriteAllTextAsync(_configPath, json);

            OnConfigChanged();
        }
        catch (Exception)
        {
            throw;
        }
    }

    protected virtual void OnConfigChanged()
    {
        ConfigChanged?.Invoke(this, EventArgs.Empty);
    }
}
