using GameVault.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameVault.Infrastructure.Persistence;

internal sealed class ThemeStore(IDbContextFactory<GameVaultDbContext> factory) : IThemeStore
{
    public Task<bool> IsLightAsync(CancellationToken token) => Task.Run(async () =>
    {
        await using var db = await factory.CreateDbContextAsync(token);
        return await db.Settings.AnyAsync(s => s.Key == "theme" && s.Value == "light", token);
    }, token);

    public Task SetLightAsync(bool light, CancellationToken token) => Task.Run(async () =>
    {
        await using var db = await factory.CreateDbContextAsync(token);
        var theme = await db.Settings.SingleOrDefaultAsync(s => s.Key == "theme", token);
        var value = light ? "light" : "dark";
        if (theme is null)
            db.Settings.Add(new AppSetting { Key = "theme", Value = value });
        else
            theme.Value = value;
        await db.SaveChangesAsync(token);
    }, token);
}
