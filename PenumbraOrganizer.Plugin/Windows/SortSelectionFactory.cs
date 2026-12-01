using PenumbraOrganizer.Plugin.Organizer;
using PenumbraOrganizer.Plugin.Organizer.BodyTypes;
using PenumbraOrganizer.Plugin.Organizer.Layouts;
using PenumbraOrganizer.Plugin.Organizer.Rules;

namespace PenumbraOrganizer.Plugin.Windows;

/// <summary>
/// Builds the Sort tab's selection from saved configuration, so the panel's first frame and a headless
/// run (the new-mod pipeline, chat commands) read the same settings the same way.
/// </summary>
public static class SortSelectionFactory
{
    /// <summary>
    /// The compiled rule set for this configuration, or null when it has no rules (so a rule-free layout stays
    /// equal to the default). Shared by the headless path and the Sort panel so their fingerprints agree.
    /// </summary>
    public static RuleSet? RulesFor(Configuration config)
    {
        var set = RuleSetCache.For(config, RaceSplitOptions.FromConfig(config));
        return set.HasRules ? set : null;
    }

    /// <summary>
    /// The category folders and creator levels that differ from the defaults, or null when none do. Shared by the
    /// headless path and the Sort panel so their fingerprints agree; cached with the profile, so free per frame.
    /// </summary>
    public static CategoryPlacement? PlacementFor(Configuration config) => LayoutProfileCache.For(config).Placement;

    /// <summary>
    /// Whether the Weapon category's Job split is on. It is read from the category layouts only (it has no legacy
    /// field), and it means two things: the Sort files Weapon rows under their job, and a scan classifies weapon-only
    /// mods as Weapon at all (Plugin.RunScan passes it to the scan).
    /// </summary>
    public static bool WeaponJobSplitFor(Configuration config) =>
        LayoutProfileCache.For(config)[Core.Classification.ModCategory.Weapon].Has(LayoutSplits.Job);

    /// <summary>
    /// Never writes the configuration: a body priority that needed repair against the label list is
    /// repaired in the returned selection only (the panel saves its own repair). An empty label list
    /// leaves the priority at its default rather than dropping every saved entry.
    /// </summary>
    public static SortSelection FromConfig(Configuration config, IReadOnlyList<string> bodyLabels)
    {
        var strategy = SortPanel.Groupings[SortPanel.GroupingIndexFor(config.SortGrouping)].Strategy;
        var priority = bodyLabels.Count == 0
            ? BodyPriority.Default([])
            : BodyPriority.Repair(config.BodyPriority, bodyLabels, out _);
        priority = priority.WithMultiBody(config.GearMultiBody);

        // The splits come from the category layouts (the legacy fields are only their rollback mirror).
        var layout = LayoutProfileCache.For(config).ToLegacy();
        var race = RaceSplitOptions.FromConfig(config);
        return new SortSelection(
            strategy, layout.SplitGear, layout.SplitNpc, layout.SplitHair,
            SortPanel.HairRaceCodeAt(SortPanel.HairRaceIndexFor(config.HairRaceCode)),
            config.MidlanderFallback, layout.SplitGearBody, layout.SplitBodyMods,
            priority,
            new LayoutOptions(
                layout.SharedHandsFeet, race.InEffect(RaceRows.Hair, layout.SplitBodyMods),
                layout.SplitEmotes, race.NullIfNoEffect(),
                Rules: RulesFor(config),
                Placement: PlacementFor(config),
                SplitWeaponByJob: WeaponJobSplitFor(config)),
            RootOnly: false);
    }
}

/// <summary>The one place a SortSelection becomes a call to <see cref="OrganizerState.Sort"/>.</summary>
public static class SortRunner
{
    public static int Run(
        OrganizerState state, SortSelection selection, Func<string, string> canonicalizeCreator, SortScope? scope)
    {
        var count = state.Sort(selection.Strategy, selection.SplitGear, selection.SplitNpc, selection.SplitHair,
            canonicalizeCreator, selection.HairPriority, selection.SplitGearBody, selection.SplitBodyMods,
            selection.BodyPriority, selection.Layout, scope);

        // A root-only pass resets every row outside its scope to its current path, so the staged paths are still one
        // coherent Sort result and "As suggested by Sort" stays available. A chosen set of mods (new-mod sorts) is
        // not something the Sort tab's settings describe, so it clears the fingerprint.
        if (scope?.Identifiers is null)
            state.MarkSortedWith(selection.Fingerprint());
        else
            state.InvalidateSortFingerprint();
        return count;
    }
}
