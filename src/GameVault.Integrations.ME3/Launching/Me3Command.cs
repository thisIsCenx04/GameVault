using System.Diagnostics;

namespace GameVault.Integrations.ME3.Launching;

public static class Me3Command
{
    // Build a command only. Validation and execution belong to the launch workflow.
    public static ProcessStartInfo Create(string executable, string profile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentException.ThrowIfNullOrWhiteSpace(profile);
        return new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            ArgumentList = { "launch", "--profile", profile }
        };
    }
}
