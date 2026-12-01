using PenumbraOrganizer.Core.Classification;

namespace PenumbraOrganizer.Plugin.Windows;

// The first-run walkthrough's reach into the Sort tab: outline a control, force a collapsed header open while a step
// points at it, and show the screen (and category) the step describes. Drawing hooks only; every decision about what a
// step points at is in FirstRunSteps.
public sealed partial class SortPanel
{
    /// <summary>Outlines the item just drawn when the walkthrough points at it. Supplied by MainWindow.</summary>
    internal Action<HighlightTarget>? Outline { get; set; }

    /// <summary>Whether the walkthrough points at a control right now. Supplied by MainWindow.</summary>
    internal Func<HighlightTarget, bool>? IsPointedAt { get; set; }

    private SortTabMode? _pendingMode;
    private ModCategory? _pendingCategory;

    /// <summary>
    /// A new walkthrough step: the screen and category the Sort tab should show, each applied once on the next frame
    /// it is drawn. Null leaves what the user chose alone.
    /// </summary>
    internal void RequestTutorialView(SortTabMode? mode, ModCategory? category)
    {
        _pendingMode = mode;
        _pendingCategory = category;
    }

    private void Point(HighlightTarget target) => Outline?.Invoke(target);

    private bool Pointed(HighlightTarget target) => IsPointedAt?.Invoke(target) ?? false;
}
