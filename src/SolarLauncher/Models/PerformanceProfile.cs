namespace SolarLauncher.Models;

public sealed record PerformanceProfile(
    PerformanceTier Tier,
    string Name,
    string Subtitle,
    string Description,
    string ExpectedResult,
    IReadOnlyDictionary<string, string> Flags)
{
    public static IReadOnlyList<PerformanceProfile> All { get; } =
    [
        new(
            PerformanceTier.Eco,
            "Eco",
            "Low-end PCs",
            "Prioritizes stable frames by reducing texture, lighting, antialiasing and grass load.",
            "Best for integrated graphics and 4–8 GB systems",
            new Dictionary<string, string>
            {
                ["DFFlagTextureQualityOverrideEnabled"] = "True",
                ["DFIntTextureQualityOverride"] = "0",
                ["FIntDebugForceMSAASamples"] = "0",
                ["DFIntDebugFRMQualityLevelOverride"] = "1",
                ["FIntFRMMaxGrassDistance"] = "0",
                ["FIntFRMMinGrassDistance"] = "0",
                ["FFlagDebugSkyGray"] = "True",
                ["FFlagDebugGraphicsPreferD3D11"] = "True"
            }),
        new(
            PerformanceTier.Balanced,
            "Balanced",
            "Mid-range PCs",
            "Keeps the world crisp while trimming the effects that most often cause frame-time spikes.",
            "Recommended for most gaming laptops and desktops",
            new Dictionary<string, string>
            {
                ["DFFlagTextureQualityOverrideEnabled"] = "True",
                ["DFIntTextureQualityOverride"] = "2",
                ["FIntDebugForceMSAASamples"] = "1",
                ["DFIntDebugFRMQualityLevelOverride"] = "6",
                ["FIntFRMMaxGrassDistance"] = "80",
                ["FIntFRMMinGrassDistance"] = "20",
                ["FFlagDebugSkyGray"] = "False",
                ["FFlagDebugGraphicsPreferD3D11"] = "True"
            }),
        new(
            PerformanceTier.Ultra,
            "Ultra",
            "High-end PCs",
            "Preserves high visual quality and antialiasing while preferring the stable Direct3D 11 path.",
            "Designed for dedicated GPUs and 16 GB+ systems",
            new Dictionary<string, string>
            {
                ["DFFlagTextureQualityOverrideEnabled"] = "True",
                ["DFIntTextureQualityOverride"] = "3",
                ["FIntDebugForceMSAASamples"] = "4",
                ["DFIntDebugFRMQualityLevelOverride"] = "10",
                ["FIntFRMMaxGrassDistance"] = "160",
                ["FIntFRMMinGrassDistance"] = "40",
                ["FFlagDebugSkyGray"] = "False",
                ["FFlagDebugGraphicsPreferD3D11"] = "True"
            })
    ];

    public static PerformanceProfile Get(PerformanceTier tier) => All.First(p => p.Tier == tier);
}
