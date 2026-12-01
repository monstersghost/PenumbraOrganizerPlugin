using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace PenumbraOrganizer.Plugin.Windows;

public sealed partial class MainWindow
{
    // Supplied by the plugin: what the first-run walkthrough is pointing at right now.
    internal Func<TutorialPoint>? TutorialHighlight { get; set; }

    private TutorialPoint _highlight = TutorialPoint.None;
    private TutorialPoint _lastHighlight = TutorialPoint.None;
    private HighlightTarget _tabToSelect;

    // Once per frame, before the tabs. A change of tab target selects that tab for ONE frame, so the
    // user can click away afterwards without the walkthrough dragging them back.
    private void RefreshTutorialHighlight()
    {
        _highlight = TutorialHighlight?.Invoke() ?? TutorialPoint.None;
        // Any change of step re-selects its tab, so moving from the Review step to the Apply step
        // (same tab) brings the user back if they clicked away in between.
        if (_highlight != _lastHighlight)
        {
            _lastHighlight = _highlight;
            _tabToSelect = _highlight.Tab;
            // The Sort tab shows the screen (and category) the step describes, once per step.
            _sortPanel.RequestTutorialView(_highlight.SortMode, _highlight.Category);
        }
    }

    /// <summary>Selects a tab for one frame (the same mechanism the walkthrough uses).</summary>
    internal void RequestTab(HighlightTarget tab) => _tabToSelect = tab;

    /// <summary>Opens the window on the Review tab (new-mod "Review first" and the chat command).</summary>
    internal void OpenOnReview()
    {
        IsOpen = true;
        RequestTab(HighlightTarget.ReviewTab);
    }

    /// <summary>Opens the window on the Protect tab (the tool-mode notices' Open Protect tab button).</summary>
    internal void OpenOnProtect()
    {
        IsOpen = true;
        RequestTab(HighlightTarget.ProtectTab);
    }

    // The flags for a tab: selects it for one frame when the walkthrough has just moved to it. The
    // caller opens the tab with these, then calls OutlineLastItem for the same target.
    private ImGuiTabItemFlags TutorialTabFlags(HighlightTarget me, ImGuiTabItemFlags extra = ImGuiTabItemFlags.None)
    {
        if (me != HighlightTarget.None && _tabToSelect == me)
        {
            _tabToSelect = HighlightTarget.None;
            return extra | ImGuiTabItemFlags.SetSelected;
        }

        return extra;
    }

    /// <summary>Whether the walkthrough is pointing at <paramref name="me"/> right now (a tab or any listed control).</summary>
    internal bool IsPointedAt(HighlightTarget me) =>
        me != HighlightTarget.None && (_highlight.Tab == me || _highlight.Targets.Contains(me));

    /// <summary>Outlines the item just drawn when the walkthrough is pointing at <paramref name="me"/>.</summary>
    internal void OutlineLastItem(HighlightTarget me)
    {
        if (!IsPointedAt(me))
            return;

        // A slow pulse so it reads as "look here" without flashing.
        var pulse = 0.65f + 0.35f * MathF.Sin((float)ImGui.GetTime() * 4f);
        var colour = ImGui.GetColorU32(new Vector4(1f, 0.82f, 0.2f, pulse));
        var pad = new Vector2(2, 2);
        ImGui.GetWindowDrawList().AddRect(
            ImGui.GetItemRectMin() - pad, ImGui.GetItemRectMax() + pad, colour, 3f, ImDrawFlags.None, 2f);
    }
}
