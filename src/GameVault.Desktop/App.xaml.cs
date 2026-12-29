using System.Diagnostics;
using System.IO;
using System.Windows;
using GameVault.Desktop.Views;
using GameVault.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GameVault.Desktop;

public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var exitCode = 0;
        var operation = "khởi động";
        try
        {
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory
            });
            builder.Logging.ClearProviders();
            var dataDirectory = builder.Configuration["GameVault:DataDirectory"]
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameVault");
            if (!Path.IsPathFullyQualified(dataDirectory))
                throw new InvalidDataException("Expected an absolute data directory.");
            builder.Services.AddGameVaultDatabase(Path.Combine(dataDirectory, "Database", "gamevault.db"));
            builder.Services.AddSingleton<MainWindow>();

            using var host = builder.Build();
            var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
            operation = "mở cơ sở dữ liệu của";
            await host.Services.InitializeDatabaseAsync(lifetime.ApplicationStopping);
            operation = "khởi động";
            await host.StartAsync();
            try
            {
                MainWindow = host.Services.GetRequiredService<MainWindow>();
                MainWindow.Closed += (_, _) => lifetime.StopApplication();
                MainWindow.Show();
            }
            catch
            {
                await host.StopAsync();
                throw;
            }

            operation = "đóng";
            await host.WaitForShutdownAsync();
        }
        catch (Exception error)
        {
            exitCode = 1;
            Trace.TraceError("GameVault {0}: {1}", operation, error.GetType().Name);
            MessageBox.Show($"Không thể {operation} GameVault. Mã lỗi: {error.GetType().Name}",
                "GameVault", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Shutdown(exitCode);
        }
    }
}
