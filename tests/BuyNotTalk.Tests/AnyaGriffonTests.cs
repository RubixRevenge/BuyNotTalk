using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Starfield;
using Xunit;

namespace BuyNotTalk.Tests;

public sealed class AnyaGriffonTests(MatiasStarfieldFixture fixture) : IClassFixture<MatiasStarfieldFixture>
{
    [Fact]
    public void GreetingStageBelongsToTheNewAtlantisQuestAndHasNoFragment()
    {
        var quest = Assert.Single(fixture.Master.Quests, q => q.FormKey == StarfieldKey(0x013497));
        Assert.Equal("DialogueUCNewAtlantis", quest.EditorID);
        Assert.Contains(quest.Stages, stage => stage.Index == 330 &&
            stage.LogEntries.Any(entry => entry.Note == "Anya Griffon Greeting Done"));
        Assert.DoesNotContain(quest.VirtualMachineAdapter?.Fragments ?? [], fragment => fragment.Stage == 330);
        var alias = Assert.Single(quest.Aliases!.OfType<IQuestReferenceAliasGetter>(), alias => alias.ID == 6);
        Assert.Equal(StarfieldKey(0x012486), alias.UniqueActor.FormKey);
        Assert.Contains(fixture.Master.Locations, location =>
            location.FormKey == StarfieldKey(0x01295A) && location.EditorID == "CityNewAtlantisLocation");
    }

    [Fact]
    public void CoordinatorChecksChoiceLocationAndQuestReadinessBeforeRequestingStage330()
    {
        var source = File.ReadAllText(MatiasStarfieldFixture.CoordinatorSourcePath);
        Assert.Contains("playerRef.IsInLocation(CityNewAtlantisLocation) && DialogueUCNewAtlantis.IsRunning()", source);
        Assert.Contains("BNT007_Config_Anya.IsEnabled() && !DialogueUCNewAtlantis.GetStageDone(330)", source);
        Assert.Contains("DialogueUCNewAtlantis.SetStage(330)", source);
        Assert.DoesNotContain("DialogueUCNewAtlantis.Start(", source);
    }

    private static FormKey StarfieldKey(uint id) => new(ModKey.FromFileName("Starfield.esm"), id);
}
