using SolarLauncher.Interop;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public static class SystemProfileAdvisor
{
    public static SystemProfile Read()
    {
        var memoryGb = NativeMethods.GetPhysicallyInstalledSystemMemory(out var memoryKb)
            ? Math.Round(memoryKb / 1024d / 1024d, 1)
            : 0;
        var cores = Environment.ProcessorCount;
        var recommendation = memoryGb > 0 && memoryGb <= 8 || cores <= 4
            ? PerformanceTier.Eco
            : memoryGb >= 16 && cores >= 8
                ? PerformanceTier.Ultra
                : PerformanceTier.Balanced;

        return new(cores, memoryGb, Environment.Is64BitOperatingSystem, recommendation);
    }
}

public sealed record SystemProfile(int LogicalProcessors, double MemoryGb, bool Is64Bit, PerformanceTier Recommendation);
