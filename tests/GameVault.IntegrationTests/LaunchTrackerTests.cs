using System.Diagnostics;
using GameVault.Infrastructure.ProcessManagement;
using GameVault.Integrations.ME3.Launching;
using Xunit;

namespace GameVault.IntegrationTests;

public sealed class LaunchTrackerTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Launch-");
    private static readonly string Fake = Path.Combine(AppContext.BaseDirectory,
        OperatingSystem.IsWindows() ? "GameVault.FakeLauncher.exe" : "GameVault.FakeLauncher");

    private ProcessStartInfo Command(string profile)
    {
        var command = Me3Command.Create(Fake, profile);
        command.WorkingDirectory = root.FullName;
        command.CreateNoWindow = true;
        return command;
    }

    public void Dispose() => root.Delete(true);

    [Fact]
    public async Task LauncherExitsBeforeGameIsDetectedAndSessionEndsOnlyAfterGameExit()
    {
        var profile = Path.Combine(root.FullName, "Thử nghiệm 01.me3");
        var detected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var game = new Process
        {
            StartInfo = new ProcessStartInfo(Fake)
            {
                ArgumentList = { "game" }, WorkingDirectory = root.FullName, CreateNoWindow = true
            }
        };
        var tracking = LaunchTracker.TrackAsync(Command(profile), launcher =>
        {
            if (!launcher.HasExited) return null;
            game.Start();
            var handle = Process.GetProcessById(game.Id);
            detected.SetResult();
            return handle;
        }, TimeSpan.FromSeconds(10));
        try
        {
            await Task.WhenAny(detected.Task, tracking).WaitAsync(TimeSpan.FromSeconds(12));
            if (tracking.IsCompleted) await tracking;
            Assert.True(detected.Task.IsCompletedSuccessfully);
            Assert.False(tracking.IsCompleted);
            Assert.Equal(profile, await File.ReadAllTextAsync(Path.Combine(root.FullName, "received")));
        }
        finally
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "stop"), "");
            if (detected.Task.IsCompletedSuccessfully) await game.WaitForExitAsync();
        }
        var session = await tracking.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(game.Id, session.ProcessId);
        Assert.Equal(DateTimeKind.Utc, session.StartedUtc.Kind);
        Assert.True(session.EndedUtc >= session.StartedUtc);
    }

    [Fact]
    public async Task LauncherFailureReportsExitCode()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            LaunchTracker.TrackAsync(Command("fail"), _ => null, TimeSpan.FromSeconds(10)));
        Assert.Contains("7", error.Message);
    }

    [Fact]
    public async Task SuccessfulLauncherWithoutGameTimesOut() =>
        await Assert.ThrowsAsync<TimeoutException>(() =>
            LaunchTracker.TrackAsync(Command("missing"), _ => null, TimeSpan.FromSeconds(1)));

    [Fact]
    public async Task MissingExecutableFailsBeforeDetection() =>
        await Assert.ThrowsAsync<System.ComponentModel.Win32Exception>(() =>
            LaunchTracker.TrackAsync(Me3Command.Create(Path.Combine(root.FullName, "missing.exe"), "test"),
                _ => null, TimeSpan.FromSeconds(1)));

    [Fact]
    public async Task CancelledLaunchDoesNotStartProcess() =>
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            LaunchTracker.TrackAsync(Me3Command.Create("nonexistent", "test"), _ => null,
                TimeSpan.FromSeconds(1), new CancellationToken(true)));
}
