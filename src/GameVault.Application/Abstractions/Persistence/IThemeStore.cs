namespace GameVault.Application.Abstractions.Persistence;

public interface IThemeStore
{
    Task<bool> IsLightAsync(CancellationToken token);
    Task SetLightAsync(bool light, CancellationToken token);
}
