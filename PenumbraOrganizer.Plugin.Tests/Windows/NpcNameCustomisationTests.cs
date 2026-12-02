using PenumbraOrganizer.Core.Classification;
using PenumbraOrganizer.Plugin.Organizer.Classification;
using PenumbraOrganizer.Plugin.Organizer.Layouts;
using PenumbraOrganizer.Plugin.Windows;

namespace PenumbraOrganizer.Plugin.Tests.Windows;

public class NpcNameCustomisationTests
{
    private static CategoryLayoutEditor Editor(NpcNameMatchMode[] mode) =>
        new(LayoutProfile.Recommended, _ => { }, () => mode[0], m => mode[0] = m);

    [Fact]
    public void ADefaultMode_IsNotACustomisation()
    {
        var editor = Editor([NpcNameMatchMode.AfterContent]);

        Assert.False(editor.IsCustom(ModCategory.NPC));
        Assert.Equal(0, editor.CustomCount);
    }

    [Theory]
    [InlineData(NpcNameMatchMode.First)]
    [InlineData(NpcNameMatchMode.Off)]
    public void ANonDefaultMode_MakesOnlyNpcCustomAndCountsOnce(NpcNameMatchMode chosen)
    {
        var editor = Editor([chosen]);

        Assert.True(editor.IsCustom(ModCategory.NPC));
        Assert.False(editor.IsCustom(ModCategory.Gear));
        Assert.Equal(1, editor.CustomCount);
    }

    [Fact]
    public void ResettingNpc_PutsTheModeBack()
    {
        var mode = new[] { NpcNameMatchMode.Off };
        var editor = Editor(mode);

        editor.Reset(ModCategory.NPC);

        Assert.Equal(NpcNameMatchMode.AfterContent, mode[0]);
        Assert.Equal(0, editor.CustomCount);
    }

    [Fact]
    public void ResettingAnotherCategory_LeavesTheModeAlone()
    {
        var mode = new[] { NpcNameMatchMode.First };
        Editor(mode).Reset(ModCategory.Gear);

        Assert.Equal(NpcNameMatchMode.First, mode[0]);
    }

    [Fact]
    public void ResetAll_PutsTheModeBack()
    {
        var mode = new[] { NpcNameMatchMode.First };
        Editor(mode).ResetAll();

        Assert.Equal(NpcNameMatchMode.AfterContent, mode[0]);
    }

    [Fact]
    public void ANonDefaultMode_OpensTheTabOnAdvanced()
    {
        Assert.Equal(SortTabMode.Advanced, CategoryLayoutEditor.InitialMode(LayoutProfile.Recommended, NpcNameMatchMode.Off));
        Assert.Equal(SortTabMode.Recommended, CategoryLayoutEditor.InitialMode(LayoutProfile.Recommended));
    }
}
