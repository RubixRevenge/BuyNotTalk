using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class KolmanLangTests : IClassFixture<MatiasStarfieldFixture>
{
    private static readonly FormKey DialogueFcNeon = StarfieldKey(0x22DAD6);
    private static readonly FormKey NeonLocation = StarfieldKey(0x15FFE);
    private static readonly FormKey KolmanActor = StarfieldKey(0x26FDDC);
    private static readonly FormKey KolmanReference = StarfieldKey(0x115442);
    private static readonly FormKey DirtyLaundry = StarfieldKey(0x2E8297);
    private static readonly FormKey SaburoSolution = StarfieldKey(0x06E0A1);
    private const ushort KolmanGreetingStage = 310;
    private const ushort JaylenPriceToggleStage = 312;
    private const ushort KolmanQuestOfferStage = 315;

    private readonly MatiasStarfieldFixture _fixture;

    public KolmanLangTests(MatiasStarfieldFixture fixture) => _fixture = fixture;

    [Fact]
    public void Kolman_IndependentMasterRecordsIdentifyActorLocationAndGreetingLifecycle()
    {
        var quest = Assert.Single(_fixture.Master.Quests, q => q.FormKey == DialogueFcNeon);
        Assert.Equal("DialogueFCNeon", quest.EditorID);

        var kolman = Assert.Single(_fixture.Master.Npcs, n => n.FormKey == KolmanActor);
        Assert.Equal("FC_Neon_KolmanLang", kolman.EditorID);

        var reference = Assert.Single(_fixture.Master.EnumerateMajorRecords<IPlacedNpcGetter>(), r => r.FormKey == KolmanReference);
        Assert.Equal(KolmanActor, reference.Base.FormKey);
        Assert.Equal(NeonLocation, reference.PersistentLocation?.FormKey);

        Assert.Contains(quest.Stages, stage => stage.Index == KolmanGreetingStage &&
            stage.LogEntries.Any(entry => entry.Note == "Kolman Lang Greeting Scene Done"));
        Assert.Contains(quest.Stages, stage => stage.Index == JaylenPriceToggleStage &&
            stage.LogEntries.Any(entry => entry.Note == "Kolman Lang - Jaylen Price TL Toggle"));
        Assert.Contains(quest.Stages, stage => stage.Index == KolmanQuestOfferStage &&
            stage.LogEntries.Any(entry => entry.Note == "Kolman Lang grants the RAD03 quest when the player asks him about work."));
    }

    [Fact]
    public void Kolman_NormalTradeTopicsLeadToGreetingCompletionAndPreserveQuestTopics()
    {
        var topics = _fixture.Master.EnumerateMajorRecords<IDialogTopicGetter>();
        var greetingTopic = Assert.Single(topics, t => t.FormKey == StarfieldKey(0x22BFF5));
        Assert.Equal(DialogueFcNeon, greetingTopic.Quest.FormKey);
        Assert.Contains(greetingTopic.Responses!, info => info.FormKey == StarfieldKey(0x22BFA4) &&
            info.SetParentQuestStage?.OnEnd == KolmanGreetingStage);

        var tradeTopic = Assert.Single(topics, t => t.FormKey == StarfieldKey(0x22BFF2));
        Assert.Equal(DialogueFcNeon, tradeTopic.Quest.FormKey);
        Assert.Contains(tradeTopic.Responses!, info => info.FormKey == StarfieldKey(0x22BFCA));

        Assert.Contains(_fixture.Master.Quests, q => q.FormKey == DirtyLaundry && q.EditorID == "FFNeonZ10");
        Assert.Contains(_fixture.Master.Quests, q => q.FormKey == SaburoSolution && q.EditorID == "FFNeonZ07");
        Assert.Empty(_fixture.Candidate.OverriddenForms ?? []);
    }

    [Fact]
    public void Kolman_ControllerCompletesOnlyKolmanGreetingAndExistingMatiasStage()
    {
        var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
        Assert.Contains("GetStageDone(310)", source, StringComparison.Ordinal);
        Assert.Contains("SetStage(310)", source, StringComparison.Ordinal);
        Assert.Contains("GetStageDone(350)", source, StringComparison.Ordinal);
        Assert.Contains("SetStage(350)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(312)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(315)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(355)", source, StringComparison.Ordinal);
        Assert.Contains("DialogueFCNeon.IsRunning()", source, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Kolman_NegativeControlsRejectJaylenAndQuestOfferStagesAsTargets()
    {
        Assert.NotEqual(KolmanGreetingStage, JaylenPriceToggleStage);
        Assert.NotEqual(KolmanGreetingStage, KolmanQuestOfferStage);
        Assert.NotEqual(StarfieldKey(0x23447B), NeonLocation);
        Assert.NotEqual(StarfieldKey(0x22DAD5), DialogueFcNeon);
    }

    private static FormKey StarfieldKey(uint id) => new(ModKey.FromFileName("Starfield.esm"), id);
}
