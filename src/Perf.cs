using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MoysBrowser;

public static class Perf
{
    private static readonly Process Proc = Process.GetCurrentProcess();
    private static TimeSpan _prevCpu = Proc.TotalProcessorTime;
    private static DateTime _prevTime = DateTime.UtcNow;

    public static double CpuPercent()
    {
        var now = DateTime.UtcNow;
        var cpu = Proc.TotalProcessorTime;
        var dur = now - _prevTime;
        double val = 0;
        if (dur.TotalMilliseconds > 0)
        {
            val = (cpu - _prevCpu).TotalMilliseconds / dur.TotalMilliseconds / Environment.ProcessorCount * 100.0;
        }
        _prevCpu = cpu;
        _prevTime = now;
        return Math.Max(0, Math.Min(100 * Environment.ProcessorCount, val));
    }

    public static long RamMB()
    {
        Proc.Refresh();
        return Proc.PrivateMemorySize64 / (1024 * 1024);
    }

    public static int TabCount { get; set; }

    // Trims the working set to free physical RAM (a "RAM Boost").
    [DllImport("psapi", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    public static void Boost()
    {
        try { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); } catch { }
        try { EmptyWorkingSet(Proc.Handle); } catch { }
    }
}
