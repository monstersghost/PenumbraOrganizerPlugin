using PenumbraOrganizer.Plugin.Organizer;
using PenumbraOrganizer.Plugin.Organizer.Classification;
using PenumbraOrganizer.Plugin.Windows;

namespace PenumbraOrganizer.Plugin.Tests.Windows;

public class NpcNameRescanNoteTests
{
    private static OrganizerModRow Row(string id) =>
        new() { Identifier = id, Name = id, Author = "x", CurrentPath = id, ProposedPath = id };

    [Fact]
    public void ADifferentModeThanTheRowsWereScannedWith_ShowsTheHint()
    {
        Assert.Equal(
            CategoryLayoutEditor.NpcNameRescanHint,
            CategoryLayoutEditor.NpcNameRescanNote(NpcNameMatchMode.AfterContent, true, NpcNameMatchMode.First));
    }

    [Theory] // Every ordered pair of different modes shows it, so no boolean reduction of the comparison passes.
    [InlineData(NpcNameMatchMode.First, NpcNameMatchMode.Off)]
    [InlineData(NpcNameMatchMode.Off, NpcNameMatchMode.First)]
    [InlineData(NpcNameMatchMode.Off, NpcNameMatchMode.AfterContent)]
    [InlineData(NpcNameMatchMode.AfterContent, NpcNameMatchMode.Off)]
    [InlineData(NpcNameMatchMode.First, NpcNameMatchMode.AfterContent)]
    public void EveryOtherPairOfDifferentModes_ShowsTheHint(NpcNameMatchMode selected, NpcNameMatchMode scannedWith)
    {
        Assert.Equal(
            CategoryLayoutEditor.NpcNameRescanHint,
            CategoryLayoutEditor.NpcNameRescanNote(selected, true, scannedWith));
    }

    [Fact]
    public void SwitchingBackBeforeRescanning_ClearsTheHint()
    {
        Assert.Null(CategoryLayoutEditor.NpcNameRescanNote(NpcNameMatchMode.First, true, NpcNameMatchMode.First));
    }

    [Fact]
    public void NoRowsOrAnUnknownScanMode_ShowsNothing()
    {
        Assert.Null(CategoryLayoutEditor.NpcNameRescanNote(NpcNameMatchMode.Off, false, NpcNameMatchMode.First));
        Assert.Null(CategoryLayoutEditor.NpcNameRescanNote(NpcNameMatchMode.Off, true, null));
    }

    [Fact] // First -> AfterContent, then a successful rescan: the published mode follows and the hint clears.
    public void ASuccessfulRescan_RecordsTheNewModeAndClearsTheHint()
    {
        var state = new OrganizerState();
        state.ReplaceScanAtomically([Row("a")], new HashSet<string>(), npcNameMatch: NpcNameMatchMode.First);
        Assert.NotNull(CategoryLayoutEditor.NpcNameRescanNote(
            NpcNameMatchMode.AfterContent, state.HasScanned, state.NpcNameMatchByScan));

        state.ReplaceScanAtomically([Row("a")], new HashSet<string>(), npcNameMatch: NpcNameMatchMode.AfterContent);

        Assert.Equal(NpcNameMatchMode.AfterContent, state.NpcNameMatchByScan);
        Assert.Null(CategoryLayoutEditor.NpcNameRescanNote(
            NpcNameMatchMode.AfterContent, state.HasScanned, state.NpcNameMatchByScan));
    }
}
