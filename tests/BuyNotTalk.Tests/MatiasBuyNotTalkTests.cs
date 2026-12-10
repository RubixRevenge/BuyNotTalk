using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class MatiasBuyNotTalkTests : IClassFixture<MatiasStarfieldFixture>
{
    private static readonly FormKey DialogueFcNeon = StarfieldKey(0x22DAD6);
    private static readonly FormKey CityNeon = StarfieldKey(0x15FFE);
    private static readonly FormKey PlayerNpc = StarfieldKey(0x000007);
    private static readonly FormKey MatiasNpc = StarfieldKey(0x26FDD4);
    private static readonly FormKey KoreKineticsLocation = StarfieldKey(0x23447B);
    private const uint ExpectedBntQuestId = 0x000800;
    private const uint MatiasCompletionStage = 350;
    private const uint MatiasMagStage = 355;

    private readonly MatiasStarfieldFixture _fixture;

    public MatiasBuyNotTalkTests(MatiasStarfieldFixture fixture) => _fixture = fixture;

    [Fact]
    public void Matias_QualifiedMasterIdentitiesMatchQuestActorAndLocations()
    {
        var dialogueQuest = Assert.Single(_fixture.Master.Quests, q => q.FormKey == DialogueFcNeon);
        Assert.Equal("DialogueFCNeon", dialogueQuest.EditorID);

        var city = Assert.Single(_fixture.Master.Locations, r => r.FormKey == CityNeon);
        Assert.Equal("CityNeonLocation", city.EditorID);

        var matias = Assert.Single(_fixture.Master.Npcs, r => r.FormKey == MatiasNpc);
        Assert.NotNull(matias.Name);

        var kore = Assert.Single(_fixture.Master.Locations, r => r.FormKey == KoreKineticsLocation);
        Assert.Equal("CityNeonTradeTowerKoreKineticsRetailLocation", kore.EditorID);
        Assert.NotEqual(city.FormKey, kore.FormKey);

        var stage350 = Assert.Single(dialogueQuest.Stages, s => s.Index == MatiasCompletionStage);
        Assert.Contains(stage350.LogEntries, e => e.Note == "Matias Durant Greeting Scene Done");
        var stage355 = Assert.Single(dialogueQuest.Stages, s => s.Index == MatiasMagStage);
        Assert.Contains(stage355.LogEntries, e => e.Note == "Matias Durant - Mag Toggle");
    }

    [Fact]
    public void Matias_InitializationQuestHasStableMasterAndStartupFlags()
    {
        Assert.True(_fixture.Candidate.IsMaster);
        Assert.Equal("BuyNotTalk.esm", _fixture.Candidate.ModKey.FileName.ToString());
        Assert.Equal(new[] { "Starfield.esm" }, _fixture.Candidate.MasterReferences.Select(m => m.Master.FileName.ToString()));
        Assert.Equal(0, _fixture.Candidate.ModHeader.InteriorCellCount);
        Assert.True(_fixture.Candidate.OverriddenForms is null || !_fixture.Candidate.OverriddenForms.Any());
        Assert.Single(_fixture.Candidate.Quests);

        var quest = Assert.Single(_fixture.Candidate.Quests);
        Assert.Equal(ExpectedBntQuestId, quest.FormKey.ID);
        Assert.Equal("BNT001_MatiasInitializationQuest", quest.EditorID);
        Assert.NotNull(quest.Data);
        Assert.True(quest.Data.Flags.HasFlag(Quest.Flag.StartGameEnabled));
        Assert.True(quest.Data.Flags.HasFlag(Quest.Flag.StartsEnabled));
        Assert.False(quest.Data.Flags.HasFlag(Quest.Flag.RunOnce));
    }

    [Fact]
    public void Matias_PlayerAliasAndAttachedScriptUseExpectedFormLinks()
    {
        var quest = Assert.Single(_fixture.Candidate.Quests);
        Assert.NotNull(quest.Aliases);
        var alias = Assert.IsAssignableFrom<IQuestReferenceAliasGetter>(Assert.Single(quest.Aliases!));
        Assert.Equal(0u, alias.ID);
        Assert.Equal("Player", alias.Name);
        Assert.Equal(PlayerNpc, alias.UniqueActor.FormKey);

        var adapter = Assert.IsAssignableFrom<IQuestAdapterGetter>(quest.VirtualMachineAdapter);
        Assert.NotNull(adapter.Aliases);
        var scriptAlias = Assert.Single(adapter.Aliases!);
        Assert.Equal(quest.FormKey, scriptAlias.Property.Object.FormKey);
        Assert.Equal(0, scriptAlias.Property.Alias);

        var script = Assert.Single(scriptAlias.Scripts);
        Assert.Equal("BNT001_MatiasPlayerAliasScript", script.Name);
        var properties = script.Properties.OfType<IScriptObjectPropertyGetter>().ToDictionary(p => p.Name, p => p.Object.FormKey);
        if (MatiasStarfieldFixture.IsRegionalBuild)
        {
            var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
            var hopeTown = source.Contains("Quest Property DialogueHopeTown ", StringComparison.Ordinal);
            var logging = source.Contains("GameplayOption Property DiagnosticLogging ", StringComparison.Ordinal);
            Assert.Equal(4 + (hopeTown ? 2 : 0) + (logging ? 1 : 0), properties.Count);
            if (hopeTown)
            {
                Assert.Equal(StarfieldKey(0x2A823E), properties["DialogueHopeTown"]);
                Assert.Equal(StarfieldKey(0x016027), properties["HopeTownLocation"]);
            }
            if (logging)
            {
                var option = Assert.Single(_fixture.Candidate.GameplayOptions);
                Assert.Equal(new FormKey(quest.FormKey.ModKey, 0x801), option.FormKey);
                Assert.Equal(option.FormKey, properties["DiagnosticLogging"]);
            }
            Assert.Equal(StarfieldKey(0x013497), properties["DialogueUCNewAtlantis"]);
            Assert.Equal(StarfieldKey(0x01295A), properties["CityNewAtlantisLocation"]);
        }
        else
        {
            Assert.Equal(2, properties.Count);
        }
        Assert.Equal(DialogueFcNeon, properties["DialogueFCNeon"]);
        Assert.Equal(CityNeon, properties["CityNeonLocation"]);
    }

    [Fact]
    public void Matias_NegativeControlsRejectMerchantActorAndKoreLocationAsInitializationTargets()
    {
        var quest = Assert.Single(_fixture.Candidate.Quests);
        Assert.NotNull(quest.Aliases);
        var alias = Assert.IsAssignableFrom<IQuestReferenceAliasGetter>(Assert.Single(quest.Aliases!));
        Assert.NotEqual(MatiasNpc, alias.UniqueActor.FormKey);

        var adapter = Assert.IsAssignableFrom<IQuestAdapterGetter>(quest.VirtualMachineAdapter);
        Assert.NotNull(adapter.Aliases);
        var scriptAlias = Assert.Single(adapter.Aliases!);
        var properties = scriptAlias.Scripts.Single().Properties.OfType<IScriptObjectPropertyGetter>().ToDictionary(p => p.Name, p => p.Object.FormKey);
        Assert.NotEqual(KoreKineticsLocation, properties["CityNeonLocation"]);
        Assert.NotEqual(StarfieldKey(0x22DAD5), properties["DialogueFCNeon"]);
    }

    [Fact]
    public void Matias_ControllerSourceRequestsOnlyStage350AndLeaves355Alone()
    {
        var sourcePath = MatiasStarfieldFixture.CoordinatorSourcePath;
        var source = File.ReadAllText(sourcePath);
        Assert.Contains("GetStageDone(350)", source, StringComparison.Ordinal);
        Assert.Contains("SetStage(350)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(355)", source, StringComparison.Ordinal);
        Assert.Contains("DialogueFCNeon.IsRunning()", source, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Matias_LocationChangeCallbackAllowsNeonChildLocationsThroughExistingGuard()
    {
        var sourcePath = MatiasStarfieldFixture.CoordinatorSourcePath;
        var source = File.ReadAllText(sourcePath);
        var start = source.IndexOf("Event Actor.OnLocationChange(", StringComparison.Ordinal);
        var end = source.IndexOf("EndEvent", start, StringComparison.Ordinal);

        Assert.True(start >= 0);
        Assert.True(end > start);
        var locationEvent = source[start..end];
        Assert.Contains("TryApplyMerchantStages()", locationEvent, StringComparison.Ordinal);
        Assert.DoesNotContain("akNewLoc == CityNeonLocation", locationEvent, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
    }

    private static FormKey StarfieldKey(uint id) => new(ModKey.FromFileName("Starfield.esm"), id);
}
