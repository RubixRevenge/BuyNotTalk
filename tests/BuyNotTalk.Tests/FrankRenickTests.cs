using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class FrankRenickTests : IClassFixture<MatiasStarfieldFixture>
{
    private static readonly FormKey DialogueFcNeon = StarfieldKey(0x22DAD6);
    private static readonly FormKey NeonLocation = StarfieldKey(0x15FFE);
    private static readonly FormKey FrankActor = StarfieldKey(0x26FDDE);
    private static readonly FormKey FrankReference = StarfieldKey(0x115443);
    private static readonly FormKey BareMetal = StarfieldKey(0x0A935F);
    private static readonly FormKey SaburoSolution = StarfieldKey(0x06E0A1);
    private const ushort FrankGreetingStage = 190;
    private const ushort StyxComplaintStage = 191;
    private const ushort WarlordStoryStage = 192;
    private const ushort BareMetalAcceptedStage = 195;
    private const ushort GraffitiSolvedStage = 200;
    private const ushort SaburoAcceptedStage = 455;

    private readonly MatiasStarfieldFixture _fixture;

    public FrankRenickTests(MatiasStarfieldFixture fixture) => _fixture = fixture;

    [Fact]
    public void Frank_IndependentRecordsIdentifyActorLocationAndSeparateStages()
    {
        var quest = Assert.Single(_fixture.Master.Quests, q => q.FormKey == DialogueFcNeon);
        Assert.Equal("DialogueFCNeon", quest.EditorID);
        Assert.Contains(quest.Stages, stage => stage.Index == FrankGreetingStage &&
            stage.LogEntries.Any(entry => entry.Note == "Frank Renick Greeting Scene Done"));
        Assert.Contains(quest.Stages, stage => stage.Index == StyxComplaintStage &&
            stage.LogEntries.Any(entry => entry.Note == "Styx Complaint"));
        Assert.Contains(quest.Stages, stage => stage.Index == WarlordStoryStage &&
            stage.LogEntries.Any(entry => entry.Note == "Frank Renick tells Warlord story"));
        Assert.Contains(quest.Stages, stage => stage.Index == BareMetalAcceptedStage &&
            stage.LogEntries.Any(entry => entry.Note == "Frank Renick Quest Accepted"));
        Assert.Contains(quest.Stages, stage => stage.Index == GraffitiSolvedStage &&
            stage.LogEntries.Any(entry => entry.Note == "Frank Renick Graffiti Solved"));

        var fragments = quest.VirtualMachineAdapter?.Fragments ?? [];
        Assert.DoesNotContain(fragments, fragment => fragment.Stage == FrankGreetingStage);
        Assert.DoesNotContain(fragments, fragment => fragment.Stage == StyxComplaintStage);
        Assert.DoesNotContain(fragments, fragment => fragment.Stage == WarlordStoryStage);
        Assert.Contains(fragments, fragment => fragment.Stage == BareMetalAcceptedStage);
        Assert.DoesNotContain(fragments, fragment => fragment.Stage == GraffitiSolvedStage);

        var frank = Assert.Single(_fixture.Master.Npcs, npc => npc.FormKey == FrankActor);
        Assert.Equal("FC_Neon_FrankRenick", frank.EditorID);
        var reference = Assert.Single(_fixture.Master.EnumerateMajorRecords<IPlacedNpcGetter>(), item => item.FormKey == FrankReference);
        Assert.Equal(FrankActor, reference.Base.FormKey);
        Assert.Equal(NeonLocation, reference.PersistentLocation?.FormKey);
        Assert.Equal("CityNeonLocation",
            Assert.Single(_fixture.Master.Locations, location => location.FormKey == NeonLocation).EditorID);
    }

    [Fact]
    public void Frank_Stage190SkipsGreetingAndOpensTradeAndOptionalDialogue()
    {
        var scenes = _fixture.Master.EnumerateMajorRecords<ISceneGetter>();
        var greeting = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D829));
        var trade = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D825));
        var styx = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D827));
        var styxPeople = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D826));
        var eye = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D828));
        var questIntro = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x160057));

        Assert.Contains(greeting.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 0));
        Assert.Contains(trade.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 1));
        Assert.Contains(styx.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 1));
        Assert.Contains(styxPeople.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 1));
        Assert.Contains(eye.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 1));
        Assert.Contains(questIntro.Conditions, condition => IsStageCondition(condition, FrankGreetingStage, 1));
        Assert.Contains(questIntro.Conditions, condition => IsStageCondition(condition, BareMetalAcceptedStage, 0));

        var topics = _fixture.Master.EnumerateMajorRecords<IDialogTopicGetter>();
        var greetingWriter = Assert.Single(Assert.Single(topics, topic => topic.FormKey == StarfieldKey(0x22DA53)).Responses!,
            info => info.FormKey == StarfieldKey(0x22D92C));
        Assert.Equal((int)FrankGreetingStage, (int)greetingWriter.SetParentQuestStage!.OnEnd);
        var questWriter = Assert.Single(Assert.Single(topics, topic => topic.FormKey == StarfieldKey(0x16021B)).Responses!,
            info => info.FormKey == StarfieldKey(0x1601CF));
        Assert.Equal((int)BareMetalAcceptedStage, (int)questWriter.SetParentQuestStage!.OnEnd);
        Assert.NotEqual(greetingWriter.FormKey, questWriter.FormKey);
    }

    [Fact]
    public void Frank_BareMetalStartsOnlyFromStage195AndSaburoQuestIsSeparate()
    {
        var quest = Assert.Single(_fixture.Master.Quests, item => item.FormKey == BareMetal);
        Assert.Equal("FFNeonZ03", quest.EditorID);
        Assert.Contains(quest.Stages, stage => stage.Index == 1 && stage.LogEntries.Any(entry => entry.Note == "Initial Scene"));

        var qfPath = Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable(MatiasStarfieldFixture.StarfieldMasterEnvironmentVariable)!)!,
            "Scripts", "Source", "Fragments", "Quests", "QF_DialogueFCNeon_0022DAD6.psc");
        var qf = File.ReadAllText(qfPath);
        var stage195 = qf.IndexOf("Fragment_Stage_0195_Item_00", StringComparison.Ordinal);
        Assert.True(stage195 >= 0);
        Assert.Contains("FFNeonZ03.Start()", qf[stage195..], StringComparison.Ordinal);
        Assert.DoesNotContain("Fragment_Stage_0190_Item_00", qf, StringComparison.Ordinal);

        var saburo = Assert.Single(_fixture.Master.Quests, item => item.FormKey == SaburoSolution);
        Assert.Equal("FFNeonZ07", saburo.EditorID);
        Assert.Contains(Assert.Single(_fixture.Master.Quests, item => item.FormKey == DialogueFcNeon).Stages,
            stage => stage.Index == SaburoAcceptedStage && stage.LogEntries.Any(entry => entry.Note == "Saburo Okadigbo - Quest Accepted"));
        Assert.Empty(_fixture.Candidate.OverriddenForms ?? []);
    }

    [Fact]
    public void Frank_ControllerSetsOnlyGreetingStageAndPreservesAllOptionalStages()
    {
        var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
        Assert.Contains("DialogueFCNeon.GetStageDone(190)", source, StringComparison.Ordinal);
        Assert.Contains("DialogueFCNeon.SetStage(190)", source, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"(?i)\bDialogueFCNeon\s*\.\s*SetStage\s*\(\s*191\s*\)", source);
        Assert.DoesNotMatch(@"(?i)\bDialogueFCNeon\s*\.\s*SetStage\s*\(\s*192\s*\)", source);
        Assert.DoesNotMatch(@"(?i)\bDialogueFCNeon\s*\.\s*SetStage\s*\(\s*195\s*\)", source);
        Assert.DoesNotMatch(@"(?i)\bDialogueFCNeon\s*\.\s*SetStage\s*\(\s*200\s*\)", source);
        Assert.DoesNotMatch(@"(?i)\bDialogueFCNeon\s*\.\s*SetStage\s*\(\s*455\s*\)", source);
        Assert.Contains("DialogueFCNeon.IsRunning()", source, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Frank_NegativeControlsRejectBareMetalAndOtherMerchantGreetingStages()
    {
        Assert.NotEqual(FrankGreetingStage, BareMetalAcceptedStage);
        Assert.NotEqual(FrankGreetingStage, StyxComplaintStage);
        Assert.NotEqual(FrankGreetingStage, WarlordStoryStage);
        Assert.NotEqual(FrankGreetingStage, SaburoAcceptedStage);
        Assert.NotEqual(StarfieldKey(0x2CDDFB), NeonLocation);
        Assert.NotEqual(StarfieldKey(0x22DAD5), DialogueFcNeon);
    }

    private static bool IsStageCondition(IConditionGetter condition, int stage, float value)
    {
        if (condition.Data is not IGetStageDoneConditionDataGetter getStageDone ||
            getStageDone.FirstParameter.Link is null || getStageDone.FirstParameter.Link.IsNull ||
            getStageDone.FirstParameter.Link.FormKey != DialogueFcNeon ||
            getStageDone.SecondParameter != stage)
        {
            return false;
        }

        var comparison = condition.GetType().GetProperty("ComparisonValue")?.GetValue(condition);
        return condition.CompareOperator.ToString() == "EqualTo" &&
            comparison is not null && Convert.ToSingle(comparison) == value;
    }

    private static FormKey StarfieldKey(uint id) => new(ModKey.FromFileName("Starfield.esm"), id);
}
