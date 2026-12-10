using Mutagen.Bethesda.Starfield;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;

namespace BuyNotTalk.Tests;

public sealed class MatiasStarfieldFixture : IDisposable
{
    public const string StarfieldMasterEnvironmentVariable = "BNT_STARFIELD_MASTER";
    public const string CandidatePluginEnvironmentVariable = "BNT_PLUGIN_PATH";

    private static string? RegionalCoordinatorSource => Environment.GetEnvironmentVariable("BNT_COORDINATOR_SOURCE");
    public static bool IsRegionalBuild => !string.IsNullOrEmpty(RegionalCoordinatorSource);
    public static string CoordinatorSourcePath => RegionalCoordinatorSource
        ?? Path.Combine(AppContext.BaseDirectory, "BNT001_MatiasPlayerAliasScript.psc");

    public IStarfieldModDisposableGetter Master { get; }
    public IStarfieldModDisposableGetter Candidate { get; }

    public MatiasStarfieldFixture()
    {
        var masterPath = RequirePath(StarfieldMasterEnvironmentVariable);
        var pluginPath = RequirePath(CandidatePluginEnvironmentVariable);
        Master = StarfieldMod.CreateFromBinaryOverlay(masterPath, StarfieldRelease.Starfield);
        var masterFlags = new Cache<IModMasterStyledGetter, ModKey>(item => item.ModKey, EqualityComparer<ModKey>.Default);
        masterFlags.Set(Master);
        Candidate = StarfieldMod.CreateFromBinaryOverlay(
            pluginPath,
            StarfieldRelease.Starfield,
            new BinaryReadParameters { MasterFlagsLookup = masterFlags });
    }

    public void Dispose()
    {
        Candidate.Dispose();
        Master.Dispose();
    }

    private static string RequirePath(string variableName)
    {
        var value = Environment.GetEnvironmentVariable(variableName);
        if (string.IsNullOrWhiteSpace(value) || !File.Exists(value))
        {
            throw new InvalidOperationException($"Set {variableName} to an existing file before running the qualified Matias test suite.");
        }

        return Path.GetFullPath(value);
    }
}
