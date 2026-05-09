using PowerManagement.Core.Models;

namespace PowerManagement.Core.Contracts;

public interface IConfigService
{
    AppConfig Config { get; }
    Task LoadAsync();
    Task SaveAsync();
    event EventHandler? ConfigChanged;
}
