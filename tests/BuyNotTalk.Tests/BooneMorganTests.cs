using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class BooneMorganTests : IClassFixture<MatiasStarfieldFixture>
{
    private static readonly FormKey DialogueFcNeon = StarfieldKey(0x22DAD6);
    private static readonly FormKey AstralLoungeLocation = StarfieldKey(0x2CDDFB);
    private static readonly FormKey BooneActor = StarfieldKey(0x2C4887);
    private static readonly FormKey BooneReference = StarfieldKey(0x2C5C0A);
    private static readonly FormKey MQ105 = StarfieldKey(0x2C1C9B);
    private static readonly FormKey RI02 = StarfieldKey(0x2AAC9C);
    private const ushort BooneGreetingStage = 100;
    private const ushort SkySuitePurchasedStage = 101;
    private const ushort VipPaymentLargeStage = 217;
    private const ushort VipPaymentSmallStage = 218;

    private readonly MatiasStarfieldFixture _fixture;

    public BooneMorganTests(MatiasStarfieldFixture fixture) => _fixture = fixture;

    [Fact]
    public void Boone_IndependentMasterRecordsIdentifyActorLocationAndDistinctStages()
    {
        var quest = Assert.Single(_fixture.Master.Quests, q => q.FormKey == DialogueFcNeon);
        Assert.Equal("DialogueFCNeon", quest.EditorID);
        Assert.Contains(quest.Stages, stage => stage.Index == BooneGreetingStage &&
            stage.LogEntries.Any(entry => entry.Note == "Boone Morgan Greeting Scene Done"));
        Assert.Contains(quest.Stages, stage => stage.Index == SkySuitePurchasedStage &&
            stage.LogEntries.Any(entry => entry.Note == "Boone Morgan - Player House Purchased"));

        var boone = Assert.Single(_fixture.Master.Npcs, npc => npc.FormKey == BooneActor);
        Assert.Equal("FC_Neon_BooneMorgan", boone.EditorID);
        var reference = Assert.Single(_fixture.Master.EnumerateMajorRecords<IPlacedNpcGetter>(), item => item.FormKey == BooneReference);
        Assert.Equal(BooneActor, reference.Base.FormKey);
        Assert.Equal(AstralLoungeLocation, reference.PersistentLocation?.FormKey);
        Assert.Equal("CityNeonTradeTowerAstralLoungeLocation",
            Assert.Single(_fixture.Master.Locations, location => location.FormKey == AstralLoungeLocation).EditorID);

        var fragments = quest.VirtualMachineAdapter?.Fragments ?? [];
        Assert.DoesNotContain(fragments, fragment => fragment.Stage == BooneGreetingStage);
        Assert.Contains(fragments, fragment => fragment.Stage == SkySuitePurchasedStage);
    }

    [Fact]
    public void Boone_GreetingSceneCompletesAtStage100AndFollowUpDialogueRequiresIt()
    {
        var scenes = _fixture.Master.EnumerateMajorRecords<ISceneGetter>();
        var intro = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D841));
        var astralLounge = Assert.Single(scenes, scene => scene.FormKey == StarfieldKey(0x22D83E));
        Assert.Contains(intro.Conditions, condition => IsStageCondition(condition, BooneGreetingStage, 0));
        Assert.Contains(astralLounge.Conditions, condition => IsStageCondition(condition, BooneGreetingStage, 1));

        var topic = Assert.Single(_fixture.Master.EnumerateMajorRecords<IDialogTopicGetter>(), item => item.FormKey == StarfieldKey(0x22D9B5));
        Assert.Equal(DialogueFcNeon, topic.Quest.FormKey);
        var writer = Assert.Single(topic.Responses!, item => item.FormKey == StarfieldKey(0x22D935));
        Assert.Equal((int)BooneGreetingStage, (int)writer.SetParentQuestStage!.OnEnd);
        Assert.Empty(writer.Conditions);
    }

    [Fact]
    public void Boone_VipPaymentSkySuiteAndRyujinStagesRemainSeparateAndCandidateDoesNotOverrideThem()
    {
        var mq105 = Assert.Single(_fixture.Master.Quests, q => q.FormKey == MQ105);
        Assert.Equal("MQ105", mq105.EditorID);
        Assert.Contains(mq105.Stages, stage => stage.Index == VipPaymentLargeStage &&
            stage.LogEntries.Any(entry => entry.Note == "Player pays Boone Large"));
        Assert.Contains(mq105.Stages, stage => stage.Index == VipPaymentSmallStage &&
            stage.LogEntries.Any(entry => entry.Note == "Player pays Boone Small"));
        Assert.Contains(mq105.VirtualMachineAdapter!.Fragments, fragment => fragment.Stage == VipPaymentLargeStage);
        Assert.Contains(mq105.VirtualMachineAdapter.Fragments, fragment => fragment.Stage == VipPaymentSmallStage);

        var ryujin = Assert.Single(_fixture.Master.Quests, q => q.FormKey == RI02);
        Assert.Equal("RI02", ryujin.EditorID);
        Assert.Contains(ryujin.Stages, stage => stage.Index == 580 &&
            stage.LogEntries.Any(entry => entry.Note == "Player got past Boone's intro and saw payment/persuade options"));
        Assert.Contains(ryujin.Stages, stage => stage.Index == 560 &&
            stage.LogEntries.Any(entry => entry.Note == "Player talked to Boone Morgan and paid bribe"));
        Assert.Empty(_fixture.Candidate.OverriddenForms ?? []);
    }

    [Fact]
    public void Boone_ControllerSetsOnlyGreetingCompletionAndLeavesPurchaseStagesAlone()
    {
        var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
        Assert.Contains("GetStageDone(100)", source, StringComparison.Ordinal);
        Assert.Contains("SetStage(100)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(101)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(217)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(218)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(560)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetStage(580)", source, StringComparison.Ordinal);
        Assert.Contains("DialogueFCNeon.IsRunning()", source, StringComparison.Ordinal);
        Assert.Contains("playerRef.IsInLocation(CityNeonLocation)", source, StringComparison.Ordinal);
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
