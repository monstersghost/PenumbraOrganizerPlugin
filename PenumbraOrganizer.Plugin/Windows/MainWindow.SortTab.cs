using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PenumbraOrganizer.Core.Services;
using PenumbraOrganizer.Core.Classification;
using PenumbraOrganizer.Plugin.LibrarySearch;
using PenumbraOrganizer.Plugin.Windows.Widgets;

namespace PenumbraOrganizer.Plugin.Windows;

public sealed partial class MainWindow
{
    private const float ManualFieldWidth = 300f;

    // The Heliosphere and Proteus modes in one line (ToolModeStatusText), with a way to the Protect tab where
    // they are changed. Warning colour when a tool's mods will not be sorted, muted otherwise; hidden when
    // there is nothing to say. Drawn in the pinned bar (SortPanel.DrawHeader), above its separator, so it stays in
    // view while the page scrolls.
    private void DrawToolModeStatus()
    {
        var (heliosphere, proteus) = ToolModeStatusText.Count(_plugin.OrganizerState.Mods);
        var config = _plugin.Config;
        if (ToolModeStatusText.Build(heliosphere, config.HeliosphereMode, proteus, config.ProteusMode) is not { } status)
            return;

        // Wraps short of the button (its label plus SmallButton's horizontal padding), so a narrow window never
        // pushes it off the line; with too little room for the text the button goes on the next line instead.
        const string buttonLabel = ToolModeStatusText.OpenProtectTabLabel + "##sort-tool-modes-protect";
        var style = ImGui.GetStyle();
        var buttonWidth = ImGui.CalcTextSize(ToolModeStatusText.OpenProtectTabLabel).X + style.FramePadding.X * 2f;
        var line = WidgetLayout.TextThenButton(
            ImGui.GetCursorPosX(), ImGui.GetContentRegionAvail().X, buttonWidth, style.ItemSpacing.X);

        ImGui.PushTextWrapPos(line.WrapX);
        if (status.Warn)
            ImGui.TextColored(PluginTheme.Warning, status.Text);
        else
            ImGui.TextColored(PluginTheme.TextMuted, status.Text);
        ImGui.PopTextWrapPos();
        if (line.ButtonOnSameLine)
            ImGui.SameLine();
        if (ImGui.SmallButton(buttonLabel))
            RequestTab(HighlightTarget.ProtectTab);
    }

    // After a sort, says when the workbook's "As suggested by Sort" export is off and what turns it back on, so the
    // Sort tab explains it too. Silent before the first sort (the Review tab says "Press Sort first").
    private void DrawWorkbookExportNote()
    {
        if (_plugin.OrganizerState.LastSortSummary is null
            || _plugin.SuggestedWorkbookUnavailableReason() is not { } reason)
            return;

        ImGui.PushTextWrapPos();
        ImGui.TextColored(PluginTheme.TextMuted, $"Workbook export \"As suggested by Sort\" is off: {reason} Scanning does not bring it back; press Sort (whole library or loose mods only) to turn it on again.");
        ImGui.PopTextWrapPos();
    }

    private void DrawSortTab()
    {
        using var tab = ImRaii.TabItem("Sort", TutorialTabFlags(HighlightTarget.SortTab));
        OutlineLastItem(HighlightTarget.SortTab);
        if (!tab)
            return;

        var gates = CurrentGates();
        _sortPanel.Outline ??= OutlineLastItem;
        _sortPanel.IsPointedAt ??= IsPointedAt;

        // The Sort button and its Group by / What to sort controls are pinned: drawn here, outside the
        // scrolling child below, so they stay in view while the rest of the tab scrolls.
        Func<IReadOnlyList<string>> bodyLabels = () => _plugin.OrganizerState.BodyLabels ?? _plugin.BundledBodyLabels;
        _sortPanel.DrawHeader(
            _plugin.OrganizerState, gates, _plugin.Config, _plugin.SaveConfig,
            _creatorCanonicalizer.Canonicalize, bodyLabels,
            () => _sortHelpRequested = true,
            () => OutlineLastItem(HighlightTarget.SortButton),
            // In the pinned bar, on both screens, for someone who opens Sort without visiting Protect.
            () =>
            {
                DrawToolModeStatus();
                DrawWorkbookExportNote();
            });

        // Fills the rest of the tab: a zero size is "all the space left", read here, after the pinned bar (status
        // line included, however many lines it wrapped to) has been drawn. ImRaii.Child ends the child when this
        // method returns, early returns below included.
        using var scroll = ImRaii.Child("##sort-scroll", Vector2.Zero, false);
        if (!scroll)
            return;

        _sortPanel.DrawBody(
            _plugin.OrganizerState, gates, _plugin.Config, _plugin.SaveConfig,
            _creatorCanonicalizer.Canonicalize, bodyLabels,
            () => _plugin.ActiveCollectionReader.ReadEnabledModDirectories());

        ImGui.Spacing();
        // Collapsed by default: most sorts never touch it. Same controls as before, labels drawn first.
        if (!ImGui.CollapsingHeader("Manual assignment##manual-assign"))
            return;

        // The wiki refresh controls return, gated on Configuration.ScrapedNpcListFeatureEnabled, when that feature ships.

        ImGui.TextUnformatted("Start Manually: check mods below, type a folder, click Assign.");

        // Labels first, like every other field on the Sort tab, at fixed widths so the Assign button still fits
        // on the folder's line at the window's 900 px minimum.
        FieldLabel.Draw("Search mods");
        ImGui.SetNextItemWidth(ManualFieldWidth);
        ImGui.InputText("##manual-assign-search", ref _manualAssignFilter, 256);
        FieldLabel.Draw("Destination folder");
        ImGui.SetNextItemWidth(ManualFieldWidth);
        ImGui.InputText("##manual-assign-folder", ref _manualFolderInput, 256);

        ImGui.SameLine();
        ImGui.BeginDisabled(!gates.CanStageProposals);
        // ### keeps the id stable while the count in the label changes, so a click is never dropped.
        var assignClicked = ImGui.Button($"Assign {_selectedManualModIdentifiers.Count} selected mods###manual-assign-button");
        ImGui.EndDisabled();
        Help.Tooltip(HelpTopics.SortManualAssign, gates.CanStageProposals ? null : ActivityGateReason);
        if (assignClicked && _manualFolderInput.Length > 0 && _selectedManualModIdentifiers.Count > 0)
        {
            var batchResults = _plugin.OrganizerState.AssignManualBatch(_selectedManualModIdentifiers, _manualFolderInput);
            var succeeded = batchResults.Count(r => r.Success);
            _lastManualAssignSummary = $"{succeeded} assigned, {batchResults.Count - succeeded} skipped (no longer eligible)";
        }

        if (_lastManualAssignSummary is not null)
            ImGui.TextUnformatted(_lastManualAssignSummary);

        // Reconcile before rendering: drop any selected identifier that is no longer present or
        // has since become protected (by any source, including a folder rule toggled on the
        // Protect tab), so stale checkmarks never display and Assign never targets them.
        var eligibleIdentifiers = _plugin.OrganizerState.Mods
            .Where(m => !m.Protected)
            .Select(m => m.Identifier)
            .ToHashSet(StringComparer.Ordinal);
        _selectedManualModIdentifiers.IntersectWith(eligibleIdentifiers);

        ImGui.Spacing();
        var manualFilter = _manualAssignFilter.Trim();
        // Stops short of the scrollbar like the cards above (WidgetLayout.CardWidth).
        using (var child = ImRaii.Child("ManualModList", new Vector2(WidgetLayout.CardWidth(0), 300), border: true))
        {
            if (child)
            {
                foreach (var mod in _plugin.OrganizerState.Mods.Where(m => !m.Protected))
                {
                    if (manualFilter.Length > 0
                        && !mod.Name.Contains(manualFilter, StringComparison.OrdinalIgnoreCase)
                        && !mod.Identifier.Contains(manualFilter, StringComparison.OrdinalIgnoreCase)
                        && !mod.CurrentPath.Contains(manualFilter, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var isSelected = _selectedManualModIdentifiers.Contains(mod.Identifier);
                    if (ImGui.Checkbox($"{mod.Name} ({mod.CurrentPath})##manual-{mod.Identifier}", ref isSelected))
                    {
                        if (isSelected)
                            _selectedManualModIdentifiers.Add(mod.Identifier);
                        else
                            _selectedManualModIdentifiers.Remove(mod.Identifier);
                    }
                }
            }
        }
    }
}
