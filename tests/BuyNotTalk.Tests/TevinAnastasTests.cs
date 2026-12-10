using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class TevinAnastasTests : IClassFixture<MatiasStarfieldFixture>
{
    private static readonly FormKey DialogueFcNeon = StarfieldKey(0x22DAD6);
    private static readonly FormKey EmporiumLocation = StarfieldKey(0x0019FC);
    private static readonly FormKey TevinActor = StarfieldKey(0x26FDE8);
    private static readonly FormKey TevinReference = StarfieldKey(0x115438);
    private static readonly FormKey MobMentality = StarfieldKey(0x063F4C);
    private static readonly FormKey Unjustified = StarfieldKey(0x082D5A);
    private static readonly FormKey SaburoSolution = StarfieldKey(0x06E0A1);
    private static readonly FormKey SolomonCalculations = StarfieldKey(0x2E4C17);
    private const ushort TevinGreetingStage = 470;
    private const ushort TevinQuestAcceptedStage = 475;
    private const ushort TevinHeadlockCompletedStage = 480;

    private readonly MatiasStarfieldFixture _fixture;

    public TevinAnastasTests(MatiasStarfieldFixture fixture) => _fixture = fixture;

    [Fact]
    public void Tevin_IndependentMasterRecordsIdentifyActorEmporiumAndSeparateQuestStage()
    {
        var quest = Assert.Single(_fixture.Master.Quests, q => q.FormKey == DialogueFcNeon);
        Assert.Equal("DialogueFCNeon", quest.EditorID);
        Assert.Contains(quest.Stages, stage => stage.Index == TevinGreetingStage &&
            stage.LogEntries.Any(entry => entry.Note == "Tevin Anastas Greeting Scene Done"));
        Assert.Contains(quest.Stages, stage => stage.Index == TevinQuestAcceptedStage &&
            stage.LogEntries.Any(entry => entry.Note == "Tevin Anastas - Quest Accepted"));
        Assert.DoesNotContain(quest.VirtualMachineAdapter?.Fragments ?? [], fragment => fragment.Stage == TevinGreetingStage);
        Assert.Contains(quest.VirtualMachineAdapter?.Fragments ?? [], fragment => fragment.Stage == TevinQuestAcceptedStage);

        var tevin = Assert.Single(_fixture.Master.Npcs, npc => npc.FormKey == TevinActor);
        Assert.Equal("FC_Neon_TevinAnastas", tevin.EditorID);
        var reference = Assert.Single(_fixture.Master.EnumerateMajorRecords<IPlacedNpcGetter>(), item => item.FormKey == TevinReference);
        Assert.Equal(TevinActor, reference.Base.FormKey);
        Assert.Equal(EmporiumLocation, reference.PersistentLocation?.FormKey);
        Assert.Equal("CityNeonEmporiumLocation",
            Assert.Single(_fixture.Master.Locations, location => location.FormKey == EmporiumLocation).EditorID);
    }

    [Fact]
    public void Tevin_Stage470SkipsGreetingAndEnablesTradeWithoutAcceptingHisQuest()
    {
        var scenes = _fixture.Master.EnumerateMajorRecords<ISceneGetter>();
        var greeting = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x229EED));
        var trade = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x229EEB));
        var questAccepted = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x160033));
        Assert.Contains(greeting.Conditions, condition => IsStageCondition(condition, TevinGreetingStage, 0));
        Assert.Contains(trade.Conditions, condition => IsStageCondition(condition, TevinGreetingStage, 1));
        Assert.Contains(questAccepted.Conditions, condition => IsStageCondition(condition, TevinGreetingStage, 1));
        Assert.Contains(questAccepted.Conditions, condition => IsStageCondition(condition, TevinQuestAcceptedStage, 0));

        var topics = _fixture.Master.EnumerateMajorRecords<IDialogTopicGetter>();
        var stage470Writer = Assert.Single(Assert.Single(topics, topic => topic.FormKey == StarfieldKey(0x229F5C)).Responses!,
            info => info.FormKey == StarfieldKey(0x229F0A));
        Assert.Equal((int)TevinGreetingStage, (int)stage470Writer.SetParentQuestStage!.OnEnd);
        var stage475Writer = Assert.Single(Assert.Single(topics, topic => topic.FormKey == StarfieldKey(0x16032E)).Responses!,
            info => info.FormKey == StarfieldKey(0x160098));
        Assert.Equal((int)TevinQuestAcceptedStage, (int)stage475Writer.SetParentQuestStage!.OnEnd);
        Assert.Empty(_fixture.Candidate.OverriddenForms ?? []);
    }

    [Fact]
    public void Tevin_ControllerSetsOnlyGreetingStageAndPreservesQuestAcceptance()
    {
        var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
        Assert.Contains("GetStageDone(470)", source, StringComparison.Ordinal);
        Assert.Contains("SetStage(470)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(475)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(480)", source, StringComparison.Ordinal);
        Assert.Contains("Stage 475 is his separate dialogue-controlled quest acceptance", source, StringComparison.Ordinal);
        Assert.Contains("DialogueFCNeon.IsRunning()", source, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Tevin_AssociatedQuestAndBookRecordsRemainSeparateFromGreetingStage()
    {
        Assert.Equal("FFNeonZ08", Assert.Single(_fixture.Master.Quests, quest => quest.FormKey == MobMentality).EditorID);
        Assert.Equal("FFNeonZ06", Assert.Single(_fixture.Master.Quests, quest => quest.FormKey == Unjustified).EditorID);
        Assert.Equal("FFNeonZ07", Assert.Single(_fixture.Master.Quests, quest => quest.FormKey == SaburoSolution).EditorID);
        Assert.Equal("AkilaLife07_Coe02_CheyenneJump",
            Assert.Single(_fixture.Master.EnumerateMajorRecords<IBookGetter>(), book => book.FormKey == SolomonCalculations).EditorID);
        Assert.Empty(_fixture.Candidate.OverriddenForms ?? []);
    }

    [Fact]
    public void Tevin_NegativeControlsRejectQuestStageAndOtherMerchantLocation()
    {
        Assert.NotEqual(TevinGreetingStage, TevinQuestAcceptedStage);
        Assert.NotEqual(TevinGreetingStage, TevinHeadlockCompletedStage);
        Assert.NotEqual(StarfieldKey(0x2CDDFB), EmporiumLocation);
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
