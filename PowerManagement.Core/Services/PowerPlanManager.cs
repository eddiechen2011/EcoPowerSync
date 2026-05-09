using System.Diagnostics;
using System.Text.RegularExpressions;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Core.Services;

public class PowerPlanManager : IPowerPlanManager
{
    private static readonly Dictionary<PowerPlanType, string> DefaultPowerPlanGuids = new()
    {
        { PowerPlanType.HighPerformance, "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" },
        { PowerPlanType.Balanced, "381b4222-f694-4f62-9a1e-4acdc6dbd597" },
        { PowerPlanType.PowerSaver, "a1841308-3541-4fab-bc81-f71556f20b4a" }
    };

    private PowerPlanType _currentPlan = PowerPlanType.Balanced;
    private readonly object _lock = new();
    private bool _initialized;
    private Dictionary<PowerPlanType, string> _powerPlanGuids = new();

    public PowerPlanType CurrentPlan
    {
        get
        {
            lock (_lock)
            {
                return _currentPlan;
            }
        }
    }

    public event EventHandler<PowerPlanChangedEventArgs>? PowerPlanChanged;

    public PowerPlanManager()
    {
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _powerPlanGuids = await DiscoverPowerPlanGuidsAsync();
        _currentPlan = await GetCurrentPlanAsync();
        _initialized = true;
    }

    private async Task<Dictionary<PowerPlanType, string>> DiscoverPowerPlanGuidsAsync()
    {
        var result = new Dictionary<PowerPlanType, string>();

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = "/list",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            string output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            var lines = output.Split('\n');
            foreach (var line in lines)
            {
                var match = Regex.Match(line, @"([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\s+\((.+?)\)");
                if (match.Success)
                {
                    var guid = match.Groups[1].Value.ToLowerInvariant();
                    var name = match.Groups[2].Value.Trim().ToLowerInvariant();

                    if (name.Contains("high performance") || name.Contains("高性能"))
                    {
                        result[PowerPlanType.HighPerformance] = guid;
                    }
                    else if (name.Contains("balanced") || name.Contains("平衡"))
                    {
                        result[PowerPlanType.Balanced] = guid;
                    }
                    else if (name.Contains("power saver") || name.Contains("节能"))
                    {
                        result[PowerPlanType.PowerSaver] = guid;
                    }
                }
            }
        }
        catch
        {
        }

        foreach (var defaultGuid in DefaultPowerPlanGuids)
        {
            if (!result.ContainsKey(defaultGuid.Key))
            {
                result[defaultGuid.Key] = defaultGuid.Value;
            }
        }

        return result;
    }

    public async Task<PowerPlanType> GetCurrentPlanAsync()
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = "/getactivescheme",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            string output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                return PowerPlanType.Balanced;
            }

            return ParsePowerPlanFromOutput(output);
        }
        catch (Exception)
        {
            return PowerPlanType.Balanced;
        }
    }

    public async Task<bool> SetPowerPlanAsync(PowerPlanType planType)
    {
        if (!_powerPlanGuids.TryGetValue(planType, out string? guid))
        {
            return false;
        }

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = $"/setactive {guid}",
                    UseShellExecute = true,
                    Verb = "runas",
                    CreateNoWindow = true
                }
            };

            process.Start();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                return false;
            }

            PowerPlanType oldPlan;
            lock (_lock)
            {
                oldPlan = _currentPlan;
                _currentPlan = planType;
            }

            OnPowerPlanChanged(oldPlan, planType);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private PowerPlanType ParsePowerPlanFromOutput(string output)
    {
        if (_powerPlanGuids.Count > 0)
        {
            foreach (var kvp in _powerPlanGuids)
            {
                if (output.IndexOf(kvp.Value, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return kvp.Key;
                }
            }
        }
        else
        {
            foreach (var kvp in DefaultPowerPlanGuids)
            {
                if (output.IndexOf(kvp.Value, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return kvp.Key;
                }
            }
        }

        string lowerOutput = output.ToLowerInvariant();
        if (lowerOutput.Contains("high performance") || lowerOutput.Contains("高性能"))
        {
            return PowerPlanType.HighPerformance;
        }
        if (lowerOutput.Contains("power saver") || lowerOutput.Contains("节能"))
        {
            return PowerPlanType.PowerSaver;
        }

        return PowerPlanType.Balanced;
    }

    protected virtual void OnPowerPlanChanged(PowerPlanType oldPlan, PowerPlanType newPlan)
    {
        PowerPlanChanged?.Invoke(this, new PowerPlanChangedEventArgs
        {
            OldPlan = oldPlan,
            NewPlan = newPlan
        });
    }
}
