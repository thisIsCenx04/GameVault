using Serilog;
using Serilog.Core;

namespace GameVault.Infrastructure.Logging;

public enum Operation { Startup, Database, Ready, Shutdown, Settings, Dispatcher, AddGame, EditGame, RemoveGame, SetFavorite, Scan }

public sealed class OperationLog : IDisposable
{
    private readonly Logger logger;

    public OperationLog(string dataDirectory)
    {
        logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(dataDirectory, "Logs", "gamevault-.log"),
                rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14,
                fileSizeLimitBytes: 2_000_000, rollOnFileSizeLimit: true,
                outputTemplate: "{Utc:O} [{Level:u3}] {Message:l}{NewLine}")
            .CreateLogger();
    }

    public void Write(Operation operation, Exception? error = null)
    {
        var entry = logger.ForContext("Utc", DateTime.UtcNow);
        if (error is null)
            entry.Information("{Operation}", operation);
        else
            entry.Error("{Operation} {ErrorType}", operation, error.GetType().Name);
    }

    public void Dispose() => logger.Dispose();
}
