using System.Diagnostics;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.Detection;

/// <summary>Checks the process list; it only reports and never closes anything.</summary>
public sealed class RunningProcessChecker : IRunningProcessChecker
{
    public IReadOnlyList<LauncherProcess> FindRunning(IEnumerable<LauncherProcess> processes)
    {
        ArgumentNullException.ThrowIfNull(processes);

        return processes.Where(IsRunning).ToList();
    }

    private static bool IsRunning(LauncherProcess process)
    {
        var matches = Process.GetProcessesByName(DetectionRules.ToProcessQueryName(process.ProcessName));

        foreach (var match in matches)
        {
            match.Dispose();
        }

        return matches.Length > 0;
    }
}
