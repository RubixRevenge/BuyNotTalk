using System.Xml.Linq;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class FomodSelectionTests
{
    private sealed record Merchant(string Name, string Flag, int Stage, int Bit);

    private static readonly Merchant[] Merchants =
    [
        new("Matias Durant — Kore Kinetics", "BNT_Matias", 350, 1),
        new("Kolman Lang — Trade Authority", "BNT_Kolman", 310, 2),
        new("Boone Morgan — Astral Lounge", "BNT_Boone", 100, 4),
        new("Tevin Anastas — The Emporium", "BNT_Tevin", 470, 8),
        new("Frank Renick — Neon Tactical", "BNT_Frank", 190, 16),
    ];

    public static IEnumerable<object[]> AllSelectionMasks =>
        Enumerable.Range(0, 32).Select(mask => new object[] { mask });

    [Fact]
    public void InstallerHasOneSelectAnyPageWithFiveRecommendedOptions()
    {
        var config = LoadConfig();
        var steps = config.Root!.Element("installSteps")!.Elements("installStep").ToArray();
        var groups = steps.Single().Element("optionalFileGroups")!.Elements("group").ToArray();
        var options = groups.Single().Element("plugins")!.Elements("plugin").ToArray();

        Assert.Single(steps);
        Assert.Single(groups);
        Assert.Equal("SelectAny", (string?)groups[0].Attribute("type"));
        Assert.Equal(Merchants.Select(x => x.Name), options.Select(x => (string?)x.Attribute("name")));
        Assert.All(options, option => Assert.Equal("Recommended", (string?)option.Element("typeDescriptor")?.Element("type")?.Attribute("name")));

        var configuredFlags = options.Select(option =>
            (Name: (string?)option.Element("conditionFlags")?.Element("flag")?.Attribute("name"),
             Value: option.Element("conditionFlags")?.Element("flag")?.Value)).ToArray();
        Assert.Equal(Merchants.Select(x => x.Flag), configuredFlags.Select(x => x.Name));
        Assert.All(configuredFlags, flag => Assert.Equal("On", flag.Value));
    }

    [Theory]
    [MemberData(nameof(AllSelectionMasks))]
    public void EverySelectionCombinationInstallsOnlyItsSelectedStageOperations(int selectedMask)
    {
        var packageRoot = RequireDirectory("BNT_FOMOD_ROOT");
        var sourceRoot = RequireDirectory("BNT_FOMOD_SOURCE_ROOT");
        var config = LoadConfig();
        var patterns = config.Root!.Element("conditionalFileInstalls")!.Element("patterns")!.Elements("pattern").ToArray();
        Assert.Equal(31, patterns.Length);

        var matching = patterns.Where(pattern =>
        {
            var dependencies = pattern.Element("dependencies")!.Elements("flagDependency");
            return dependencies.All(dependency =>
            {
                var merchant = Assert.Single(Merchants, candidate => candidate.Flag == (string?)dependency.Attribute("flag"));
                return (string?)dependency.Attribute("value") == "On" && (selectedMask & merchant.Bit) != 0;
            });
        }).Select(pattern =>
        {
            var file = Assert.Single(pattern.Element("files")!.Elements("file"));
            return (Priority: int.Parse((string)file.Attribute("priority")!), Source: (string)file.Attribute("source")!);
        }).ToArray();

        var expectedSource = selectedMask == 0
            ? @"Variants\00\Scripts\BNT001_MatiasPlayerAliasScript.pex"
            : @"Variants\" + selectedMask.ToString("D2") + @"\Scripts\BNT001_MatiasPlayerAliasScript.pex";
        Assert.Equal(selectedMask, matching.Length == 0 ? 0 : matching.Max(x => x.Priority));
        string resolvedSource;
        if (matching.Length == 0)
        {
            Assert.Equal(0, selectedMask);
            resolvedSource = Assert.Single(config.Root.Element("requiredInstallFiles")!.Elements("file"), file => (string?)file.Attribute("source") == expectedSource).Attribute("source")!.Value;
        }
        else
        {
            var winningPriority = matching.Max(x => x.Priority);
            resolvedSource = Assert.Single(matching, x => x.Priority == winningPriority).Source;
        }
        Assert.Equal(expectedSource, resolvedSource);

        var maskName = selectedMask.ToString("D2");
        var pexPath = Path.Combine(packageRoot, "Variants", maskName, "Scripts", "BNT001_MatiasPlayerAliasScript.pex");
        var sourcePath = Path.Combine(sourceRoot, maskName, "BNT001_MatiasPlayerAliasScript.psc");
        Assert.True(File.Exists(pexPath), $"Missing PEX for selection mask {selectedMask}.");
        Assert.True(File.Exists(sourcePath), $"Missing generated source for selection mask {selectedMask}.");
        var source = File.ReadAllText(sourcePath);
        Assert.Contains("Quest Property DialogueFCNeon Auto Const Mandatory", source, StringComparison.Ordinal);
        Assert.Contains("Location Property CityNeonLocation Auto Const Mandatory", source, StringComparison.Ordinal);
        Assert.DoesNotContain("BNT-FOMOD-", source, StringComparison.Ordinal);
        foreach (var merchant in Merchants)
        {
            var stageCall = $"SetStage({merchant.Stage})";
            if ((selectedMask & merchant.Bit) != 0)
            {
                Assert.Contains(stageCall, source, StringComparison.Ordinal);
            }
            else
            {
                Assert.DoesNotContain(stageCall, source, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void FomodXmlReferencesExistingPackageFilesAndOneStableEsm()
    {
        var root = RequireDirectory("BNT_FOMOD_ROOT");
        var config = LoadConfig();
        var infoPath = Path.Combine(root, "fomod", "info.xml");
        Assert.True(File.Exists(infoPath));
        _ = XDocument.Load(infoPath);
        Assert.Equal("BuyNotTalk.esm", Assert.Single(config.Root!.Element("requiredInstallFiles")!.Elements("file"), file => ((string?)file.Attribute("destination"))?.EndsWith(".esm", StringComparison.OrdinalIgnoreCase) == true).Attribute("destination")!.Value);

        var fileReferences = config.Descendants().Where(element => element.Name.LocalName is "file" or "folder");
        var rootPrefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        foreach (var reference in fileReferences)
        {
            var relative = ((string?)reference.Attribute("source"))?.Replace('\\', Path.DirectorySeparatorChar)
                ?? throw new InvalidDataException("FOMOD file reference is missing its source path.");
            var full = Path.GetFullPath(Path.Combine(root, relative));
            Assert.StartsWith(rootPrefix, full, StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(full), $"Missing FOMOD source file: {relative}");
        }

        Assert.Single(Directory.EnumerateFiles(root, "BuyNotTalk.esm", SearchOption.AllDirectories));
        Assert.Equal(32, Directory.EnumerateFiles(Path.Combine(root, "Variants"), "BNT001_MatiasPlayerAliasScript.pex", SearchOption.AllDirectories).Count());
        Assert.False(File.Exists(Path.Combine(root, "BNT001_MatiasPlayerAliasScript.pex")));
    }

    private static XDocument LoadConfig()
    {
        var path = Path.Combine(RequireDirectory("BNT_FOMOD_ROOT"), "fomod", "ModuleConfig.xml");
        return XDocument.Load(path, LoadOptions.None);
    }

    private static string RequireDirectory(string environmentVariable)
    {
        var value = Environment.GetEnvironmentVariable(environmentVariable);
        if (string.IsNullOrWhiteSpace(value) || !Directory.Exists(value))
        {
            throw new InvalidOperationException($"Set {environmentVariable} to the generated BNT-006 build directory before running tests.");
        }

        return Path.GetFullPath(value);
    }
}
