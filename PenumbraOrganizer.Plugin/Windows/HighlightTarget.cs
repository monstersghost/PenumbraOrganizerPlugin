namespace PenumbraOrganizer.Plugin.Windows;

/// <summary>
/// Something in the main window the first-run walkthrough can point at. The window outlines it and,
/// for a tab, switches to it. Public with no behaviour so <see cref="FirstRunSteps"/> can be tested.
/// </summary>
public enum HighlightTarget
{
    None,
    ScanTab,
    ProtectTab,
    SortTab,
    ReviewTab,
    HistoryTab,
    HelpTab,
    RefreshButton,
    SortButton,
    ApplyButton,
    SortModeSwitch,
    SortGroupBy,
    SortExamples,
    SortCategoryList,
    SortSelectAll,
    SortResetAll,
    SortBodyPriority,
    SortGearMultiBody,
    SortRules,
    SortAutoSort,
}

/// <summary>
/// Everything one walkthrough step points at: a tab to switch to, any number of controls to outline,
/// and, for the Sort tab, the screen (and category) it should be showing. Static per step, so the
/// same instance comes back every frame and a change of step is a change of reference.
/// </summary>
public sealed record TutorialPoint(
    HighlightTarget Tab,
    IReadOnlyList<HighlightTarget> Targets,
    SortTabMode? SortMode = null,
    PenumbraOrganizer.Core.Classification.ModCategory? Category = null)
{
    public static readonly TutorialPoint None = new(HighlightTarget.None, []);

    /// <summary>The first control, kept for steps that point at exactly one.</summary>
    public HighlightTarget Button => Targets.Count > 0 ? Targets[0] : HighlightTarget.None;
}
