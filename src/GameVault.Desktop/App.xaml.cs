using System.Diagnostics;
using System.IO;
using System.Windows;
using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Detection;
using GameVault.Desktop.Views;
using GameVault.Desktop.ViewModels;
using GameVault.Infrastructure.Logging;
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
        var operation = Operation.Startup;
        OperationLog? log = null;
        try
        {
            var dataDirectory = Environment.GetEnvironmentVariable("GameVault__DataDirectory")
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameVault");
            if (!Path.IsPathFullyQualified(dataDirectory))
                throw new InvalidDataException("Expected an absolute data directory.");
            log = new OperationLog(dataDirectory);
            log.Write(operation);
            DispatcherUnhandledException += OnDispatcherError;
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory
            });
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton(log);
            builder.Services.AddGameVaultDatabase(Path.Combine(dataDirectory, "Database", "gamevault.db"));
            builder.Services.AddSingleton<IDefinitionCatalog>(
                new DefinitionCatalog(Path.Combine(AppContext.BaseDirectory, "definitions")));
            builder.Services.AddSingleton<ISteamScanner, SteamScanner>();
            builder.Services.AddSingleton<MainWindow>();
            builder.Services.AddSingleton<MainWindowViewModel>();
            builder.Services.AddSingleton<LibraryViewModel>();

            using var host = builder.Build();
            var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
            operation = Operation.Database;
            await host.Services.InitializeDatabaseAsync(lifetime.ApplicationStopping);
            var model = host.Services.GetRequiredService<MainWindowViewModel>();
            await model.LoadAsync(lifetime.ApplicationStopping);
            operation = Operation.Startup;
            await host.StartAsync();
            try
            {
                MainWindow = host.Services.GetRequiredService<MainWindow>();
                MainWindow.Closed += (_, _) => lifetime.StopApplication();
                MainWindow.Show();
                log.Write(Operation.Ready);
            }
            catch
            {
                await host.StopAsync();
                throw;
            }

            operation = Operation.Shutdown;
            await host.WaitForShutdownAsync();
            model.Library.ScanSteamCommand.Cancel();
            if (model.Library.ScanSteamCommand.ExecutionTask is { } scanning)
                await scanning;
            if (model.ToggleThemeCommand.ExecutionTask is { } saving)
                await saving;
            if (model.Library.SaveCommand.ExecutionTask is { } savingGame)
                await savingGame;
            if (model.Library.RemoveCommand.ExecutionTask is { } removingGame)
                await removingGame;
            if (model.Library.ToggleFavoriteCommand.ExecutionTask is { } updatingFavorite)
                await updatingFavorite;
            log.Write(operation);
        }
        catch (Exception error)
        {
            exitCode = 1;
            Report(operation, error);
        }
        finally
        {
            DispatcherUnhandledException -= OnDispatcherError;
            log?.Dispose();
            Shutdown(exitCode);
        }

        void OnDispatcherError(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs args)
        {
            args.Handled = true;
            exitCode = 1;
            Report(Operation.Dispatcher, args.Exception);
            MainWindow?.Close();
        }

        void Report(Operation failed, Exception error)
        {
            log?.Write(failed, error);
            Trace.TraceError("GameVault {0}: {1}", failed, error.GetType().Name);
            var message = failed switch
            {
                Operation.Database => "Không thể mở cơ sở dữ liệu. Kiểm tra quyền truy cập và bản sao lưu.",
                Operation.Dispatcher => "Giao diện gặp lỗi. Ứng dụng sẽ đóng.",
                Operation.Shutdown => "Ứng dụng gặp lỗi khi đóng.",
                _ => "Không thể khởi động. Kiểm tra cấu hình ứng dụng."
            };
            MessageBox.Show($"GameVault · {message}\nMã lỗi: {error.GetType().Name}",
                "GameVault", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
