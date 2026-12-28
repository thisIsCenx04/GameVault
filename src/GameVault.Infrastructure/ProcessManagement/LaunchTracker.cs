using System.Diagnostics;

namespace GameVault.Infrastructure.ProcessManagement;

public sealed record TrackedSession(int ProcessId, DateTime StartedUtc, DateTime EndedUtc);

public static class LaunchTracker
{
    // The detector transfers ownership of a newly identified game process handle.
    public static async Task<TrackedSession> TrackAsync(ProcessStartInfo command,
        Func<Process, Process?> detectGame, TimeSpan startupTimeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(detectGame);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(startupTimeout, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();
        using var launcher = Process.Start(command)
            ?? throw new InvalidOperationException("Launcher did not start.");
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < startupTimeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (launcher.HasExited && launcher.ExitCode != 0)
                throw new InvalidOperationException($"Launcher exited with code {launcher.ExitCode}.");

            using var game = detectGame(launcher);
            if (game is not null)
            {
                var started = game.StartTime.ToUniversalTime();
                await game.WaitForExitAsync(cancellationToken);
                return new TrackedSession(game.Id, started, DateTime.UtcNow);
            }
            await Task.Delay(50, cancellationToken);
        }
        throw new TimeoutException("Game process was not detected before the startup timeout.");
    }
}
