using PowerManagement.Host.Models;

namespace PowerManagement.Host.Services;

public interface ISettingsService
{
    AppSettings Settings { get; }
    Task LoadAsync();
    Task SaveAsync();
}
