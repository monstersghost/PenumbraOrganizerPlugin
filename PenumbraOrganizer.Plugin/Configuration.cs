using Dalamud.Configuration;

namespace PenumbraOrganizer.Plugin;

public sealed class Configuration : IPluginConfiguration
{
    /// <summary>
    /// 2: folder protection is a rule map (protect/exclude) rather than a set of protected
    /// folders. <see cref="MigrateToCurrentVersion"/> carries a v1 file across.
    /// </summary>
    public const int CurrentVersion = 2;

    public int Version { get; set; } = CurrentVersion;

    public HashSet<string> ProtectedModIdentifiers { get; set; } = [];

    /// <summary>
    /// Pre-v2 protected folders. <see cref="MigrateToCurrentVersion"/> reads it once and empties it.
    /// It is then maintained as a write-only compatibility projection of the protect rules (excludes
    /// are not representable), so a rollback to a pre-v2 build keeps its folder protection. The
    /// version guard stops a v2 build ever reading it back.
    /// </summary>
    public HashSet<string> ProtectedFolderPaths { get; set; } = [];

    /// <summary>Folders whose node is open in the Protect tab's tree.</summary>
    /// <remarks>
    /// Persisted because the tree defaults to collapsed, and re-digging to the same hair subfolder
    /// every session is the complaint the tree exists to answer. Holds paths that no longer exist
    /// harmlessly: a path with no node is simply never consulted.
    /// </remarks>
    public HashSet<string> ExpandedProtectFolders { get; set; } = [];

    /// <summary>Folder path -> true (protect) / false (exclude). Replaces ProtectedFolderPaths.</summary>
    public Dictionary<string, bool> FolderProtectionRules { get; set; } = [];

    /// <summary>
    /// Every mod identifier any scan has ever resolved as Heliosphere-managed.
    /// </summary>
    /// <remarks>
    /// Persisted so a mod is not silently unprotected during the window where its
    /// <c>heliosphere.json</c> is absent - which is what a Heliosphere update looks like on disk.
    /// Only ever grows: an entry that is no longer managed costs one unnecessary protection the user
    /// can untick, whereas dropping one costs a mod being moved out from under Heliosphere.
    /// </remarks>
    public HashSet<string> KnownHeliosphereIdentifiers { get; set; } = [];

    public Organizer.ApplyOperationSummary? LastApply { get; set; }

    public Organizer.RestoreOperationSummary? LastRestore { get; set; }

    public Organizer.FolderCleanupOperationSummary? LastFolderCleanup { get; set; }

    public Organizer.FolderCleanupRollbackOperationSummary? LastFolderCleanupRollback { get; set; }

    /// <summary>
    /// Set once the first-run walkthrough has been shown and dismissed.
    /// </summary>
    /// <remarks>
    /// A plain <c>bool</c>, and that is a decision rather than an oversight. A config written before
    /// 0.6.0 has no such property, so it deserialises to <c>false</c> and an upgrading user sees the
    /// walkthrough once - which is the intent: 0.6.0 replaced the entire sort control, moved NPC
    /// name handling and added a Help tab, so existing users have as much to be shown as new ones.
    /// <para>
    /// The plan this came from specified <c>bool?</c> plus a resolver, precisely to tell "old config
    /// predating this field" from "fresh config" and to spare upgraders the walkthrough. That was
    /// reversed deliberately (maintainer decision, 2026-08-10). To restore it, make this nullable
    /// and resolve it against whether <c>GetPluginConfig</c> returned non-null.
    /// </para>
    /// </remarks>
    public bool FirstRunTutorialSeen { get; set; }

    /// <summary>
    /// Opt in to unioning the wiki-scraped NPC name list with the bundled static one. Off by
    /// default, and inert on its own - every consumer reads the conjunction with
    /// <see cref="ScrapedNpcListFeatureEnabled"/>, never this value alone.
    /// </summary>
    public bool UseScrapedNpcNameList { get; set; }

    /// <summary>
    /// The user's body ranking, first is highest. Set once and left: most people use one body per
    /// character, so unlike the sort strategy this is a preference, not a per-sort choice. Repaired
    /// against the current body list on load by <c>BodyPriority.Normalize</c>, so a stale entry or a
    /// body added by a later release never breaks it.
    /// </summary>
    public List<string> BodyPriority { get; set; } = [];

    /// <summary>How a gear mod whose content names several bodies is filed. 0 = by priority (today).</summary>
    public PenumbraOrganizer.Plugin.Organizer.BodyTypes.MultiBodyGear GearMultiBody { get; set; }

    /// <summary>
    /// How a mod's title is used to classify it as an NPC. Read when a scan starts and published with the rows, so a
    /// change needs a rescan. The initializer is the default for a fresh install AND for an older saved config that
    /// lacks the property; the plain default is <see cref="PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent"/>.
    /// </summary>
    public PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode NpcNameMatch { get; set; }
        = PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent;

    /// <summary>The setting every reader uses: the saved value, or AfterContent when it is not a defined mode.</summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode NpcNameMatchEffective =>
        Enum.IsDefined(NpcNameMatch)
            ? NpcNameMatch
            : PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent;

    /// <summary>The hair priority race code ("1801"), or null for None. A set-once preference.</summary>
    public string? HairRaceCode { get; set; }

    /// <summary>The Midlander hair fallback. A set-once preference.</summary>
    public bool MidlanderFallback { get; set; }

    /// <summary>The Sort tab's Group by, as a <c>SortStrategy</c> name; null means the default.</summary>
    public string? SortGrouping { get; set; }

    /// <summary>The Sort tab's split checkboxes, kept between sessions.</summary>
    public bool SortSplitGear { get; set; }
    public bool SortSplitNpc { get; set; } = true;
    public bool SortSplitHair { get; set; }
    public bool SortSplitGearBody { get; set; }
    public bool SortSplitBodyMods { get; set; }

    /// <summary>Gear: hands and feet in the plain slot folders, not under a body. Off keeps 0.6.4.0 behavior.</summary>
    public bool SortSharedHandsFeet { get; set; }

    /// <summary>Hair: split by race, with a Multi-race folder. Off keeps 0.6.4.0 behavior.</summary>
    public bool SortSplitHairByRace { get; set; }

    /// <summary>
    /// Race split master switch. Null means "not migrated yet": <see cref="MigrateRaceSplit"/> fills it
    /// from the legacy <see cref="SortSplitHairByRace"/>. Nullable on purpose, because every other
    /// property here is non-nullable with a default and "absent" could not be told from "default" (an
    /// older build that re-saves the file drops fields it does not know).
    /// </summary>
    public bool? RaceSplitEnabled { get; set; }

    /// <summary>Ticked rows of the Race section as names (see <c>RaceRowNames</c>). Null means all ticked.</summary>
    /// <remarks>No initializer: Newtonsoft appends to a pre-filled list instead of replacing it.</remarks>
    public List<string>? RaceSplitRows { get; set; }

    /// <summary>The user's ranked races for choosing a folder for a multi-race mod, highest first. May be partial.</summary>
    public List<string> RacePriority { get; set; } = [];

    /// <summary>On: a multi-race mod goes to Multi-race. Off: it goes to the top-ranked race it covers.</summary>
    public bool SendMultiRaceToMultiRace { get; set; } = true;

    /// <summary>Whether the Hair row is in effect: the master is on and Hair is ticked (or no row was ever unticked).</summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public bool EffectiveHairRaceSplit =>
        RaceSplitEnabled == true && (RaceSplitRows is null || RaceSplitRows.Contains("Hair"));

    /// <summary>
    /// Fills the race settings once, while <see cref="RaceSplitEnabled"/> is null. An old hair-race user gets
    /// master on with only Hair ticked, so nothing else moves; everyone else gets master off with every row
    /// ticked (the fresh-install state). Never re-runs once the master has a value.
    /// </summary>
    public void MigrateRaceSplit()
    {
        if (RaceSplitEnabled is not null)
            return;

        if (SortSplitHairByRace)
        {
            RaceSplitEnabled = true;
            RaceSplitRows = ["Hair"];
        }
        else
        {
            RaceSplitEnabled = false;
            RaceSplitRows = null;
        }
    }

    /// <summary>
    /// Rewrites the legacy hair checkbox from the EFFECTIVE Hair row (not from the master alone), so a
    /// downgrade keeps the user's hair behavior. <see cref="HairRaceCode"/> and <see cref="MidlanderFallback"/>
    /// are never touched.
    /// </summary>
    public void SyncLegacyRaceFields() => SortSplitHairByRace = EffectiveHairRaceSplit;

    /// <summary>Animation: split Emotes by the emote a mod replaces. Off keeps 0.6.5.0 behavior.</summary>
    public bool SortSplitEmotes { get; set; }

    /// <summary>The template creator's fallback grouping (a <c>SortStrategy</c> name) and its two splits.</summary>
    public string? TemplateExportGrouping { get; set; }
    public bool TemplateExportSplitGear { get; set; }
    public bool TemplateExportSplitNpc { get; set; } = true;
    public bool TemplateExportSplitHair { get; set; }
    public bool TemplateExportSplitGearBody { get; set; }
    public bool TemplateExportSplitBodyMods { get; set; }

    /// <summary>
    /// The custom workbook categories (code 17 and up) from the last accepted import. Only a seed for the next
    /// export: the sheet always wins at import and this is never consulted then.
    /// </summary>
    public List<WorkbookCustomCode> WorkbookCustomCodes { get; set; } = [];

    /// <summary>The Sort tab's keyword rules, in priority order. Empty means no rules.</summary>
    public List<SortRuleEntry> SortRules { get; set; } = [];

    /// <summary>
    /// Bumped by whoever edits <see cref="SortRules"/>; the compiled-rule cache keys on it so the Review tab's
    /// per-frame selection never re-parses. Not saved: a loaded config starts at 0 and the cache is cold.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public int SortRulesVersion { get; set; }

    /// <summary>
    /// The categories whose layout the user changed from Recommended, one entry each; a category not listed
    /// follows Recommended. Null means "not migrated yet": <see cref="MigrateCategoryLayouts"/> fills it from the
    /// legacy Sort fields. Nullable and without an initializer for the same reason as <see cref="RaceSplitEnabled"/>:
    /// an older build that re-saves the file drops it, and the next load must migrate again.
    /// </summary>
    /// <remarks>Replace the list (or bump <see cref="CategoryLayoutsVersion"/>) to change it: the profile cache keys on both.</remarks>
    public List<CategoryLayoutEntry>? CategoryLayouts { get; set; }

    /// <summary>
    /// Bumped by whoever replaces or edits <see cref="CategoryLayouts"/>; the profile cache keys on it. Not saved.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public int CategoryLayoutsVersion { get; set; }

    /// <summary>
    /// A first install: no layout overrides (every category follows Recommended) and the legacy fields written
    /// from Recommended, so a downgrade to a build without layouts keeps the same splits. The Plugin uses this
    /// only when Dalamud has no saved config; an existing config is migrated instead.
    /// </summary>
    /// <remarks>
    /// Caveat: Dalamud's <c>GetPluginConfig()</c> also returns null after a config wipe, a reinstall that removed
    /// the file, or a file that failed to deserialize. That user is treated as a first install and gets
    /// Recommended, so the next Sort proposes moving most of an existing library. Nothing here can tell those
    /// cases apart; the in-game checklist and the release notes say so whenever Recommended changes (categories
    /// never stored as overrides follow the new Recommended).
    /// </remarks>
    public static Configuration CreateFresh()
    {
        var config = new Configuration
        {
            CategoryLayouts = [],
            RaceSplitEnabled = false,
            NpcNameMatch = PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent,
        };
        config.SyncLegacyLayoutFields();
        return config;
    }

    /// <summary>
    /// Fills <see cref="CategoryLayouts"/> once, while it is null, with the overrides that reproduce the legacy
    /// fields exactly (only categories that differ from Recommended are stored). Runs after
    /// <see cref="MigrateRaceSplit"/>, whose result it reads. Never re-runs once the list exists; the legacy
    /// fields are left as they are (they already describe the same layout).
    /// </summary>
    public void MigrateCategoryLayouts()
    {
        if (CategoryLayouts is not null)
            return;

        CategoryLayouts = Organizer.Layouts.LayoutOverrides.Write(
            Organizer.Layouts.LayoutProfile.FromLegacy(Organizer.Layouts.LegacyLayout.ReadFields(this)));
        CategoryLayoutsVersion++;
    }

    /// <summary>
    /// Saves a whole profile: the overrides (categories that differ from Recommended) as a NEW list, a version
    /// bump for the cache, and the legacy mirror. The caller saves the file.
    /// </summary>
    public void SaveLayoutProfile(Organizer.Layouts.LayoutProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        CategoryLayouts = Organizer.Layouts.LayoutOverrides.Write(profile);
        CategoryLayoutsVersion++;
        SyncLegacyLayoutFields();
    }

    /// <summary>
    /// Rewrites the legacy Sort fields from the effective layout (the rollback mirror, as for
    /// <see cref="ProtectedFolderPaths"/>), so a build without layouts sorts with the same splits, and ends with
    /// <see cref="SyncLegacyRaceFields"/>. Folders, creator levels and the Weapon Job split have no legacy field and
    /// are lost on such a downgrade (an older build also drops "Job" from a saved Weapon layout, as an unknown split).
    /// Does nothing before migration.
    /// </summary>
    public void SyncLegacyLayoutFields()
    {
        if (CategoryLayouts is null)
            return;

        var legacy = Organizer.Layouts.LayoutProfileCache.For(this).ToLegacy();
        SortSplitGear = legacy.SplitGear;
        SortSplitNpc = legacy.SplitNpc;
        SortSplitHair = legacy.SplitHair;
        SortSplitGearBody = legacy.SplitGearBody;
        SortSplitBodyMods = legacy.SplitBodyMods;
        SortSharedHandsFeet = legacy.SharedHandsFeet;
        SortSplitEmotes = legacy.SplitEmotes;
        RaceSplitRows = Organizer.RaceRowNames.ToNames(legacy.RaceRows);
        SyncLegacyRaceFields();
    }

    /// <summary>What the sorter does with Heliosphere-managed mods. Protected until the user says otherwise.</summary>
    public Organizer.ToolMode HeliosphereMode { get; set; } = Organizer.ToolMode.Protected;

    /// <summary>What the sorter does with mods Proteus made. Protected until the user says otherwise.</summary>
    public Organizer.ToolMode ProteusMode { get; set; } = Organizer.ToolMode.Protected;

    /// <summary>
    /// Place Proteus's own managed mod at the root instead of keeping it protected. It is plumbing the
    /// user did not choose, so it is protected by default and outside the three modes.
    /// </summary>
    public bool ProteusManagedAtRoot { get; set; }

    /// <summary>Top-level folders kept as the top level while their mods are sorted beneath them.</summary>
    public List<string> SortInsideFolders { get; set; } = [];

    /// <summary>What happens when mods are installed. Ask until the user opts into automatic.</summary>
    public Organizer.Collections.NewModAction NewModAction { get; set; } = Organizer.Collections.NewModAction.Ask;

    /// <summary>
    /// Show the floating new-mod popup. Off keeps new mods pending pending without a
    /// popup. Additive: a config written before this existed reads true.
    /// </summary>
    public bool ShowNewModPopup { get; set; } = true;

    /// <summary>The folder unused mods are moved under.</summary>
    public string UnusedFolderName { get; set; } = "Unused";

    /// <summary>Sort into one root folder per Penumbra collection first.</summary>
    public bool SortByCollection { get; set; }

    public Organizer.Collections.CollectionSharedRule CollectionSharedRule { get; set; } =
        Organizer.Collections.CollectionSharedRule.SharedFolder;

    public string CollectionSharedFolderName { get; set; } = "Shared";

    public Organizer.Collections.CollectionUnusedRule CollectionUnusedRule { get; set; } =
        Organizer.Collections.CollectionUnusedRule.UnusedFolder;

    /// <summary>Collection folder names the last collection sort used, so a later sort can still strip them.</summary>
    public List<string> CollectionFolderNamesInUse { get; set; } = [];

    /// <summary>The three settings above, with an unknown stored mode read as Protected.</summary>
    [Newtonsoft.Json.JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public Organizer.ToolPolicy ToolPolicy =>
        Organizer.ToolPolicy.From((int)HeliosphereMode, (int)ProteusMode, ProteusManagedAtRoot, SortInsideFolders ?? []);

    /// <summary>
    /// 0.6.0 ships with the scraped list unavailable: the crash whose correlation motivated this
    /// work has not been reproduced, so nothing may load a 20,000-name list yet. Flipping this to
    /// true is a deliberate release decision made after that verification, not a config edit.
    /// </summary>
    /// <remarks>
    /// public, not internal: this repo has no InternalsVisibleTo, so an internal const is
    /// unreachable from the test project and the test asserting the feature ships disabled would
    /// not compile.
    /// </remarks>
    public const bool ScrapedNpcListFeatureEnabled = false;

    /// <summary>
    /// Brings a config loaded from disk up to <see cref="CurrentVersion"/>. Safe to call on a
    /// fresh config (which is already current), and idempotent by way of the DATA rather than of
    /// a version check.
    /// </summary>
    /// <remarks>
    /// Every entry of <see cref="ProtectedFolderPaths"/> becomes a protect rule, which is exactly
    /// what it meant, so behaviour after an upgrade is identical and nothing needs re-ticking.
    /// TryAdd, not an assignment: a rule already in the map was written by this version and is
    /// newer than the legacy field - notably an exclude, which the legacy field cannot express.
    /// <para>
    /// Deliberately NOT guarded on <see cref="Version"/>, and the legacy field is deliberately NOT
    /// cleared. This plugin ships testing builds that users opt into and can roll back from, so
    /// the round trip has to survive: a pre-v2 build keeps protecting folders because the legacy
    /// field is still there, keeps writing that field itself, and re-saves Version as 2 - so a
    /// version-guarded migration would skip on the way back up and drop every folder the user
    /// protected while on the old build. Reading the field every time costs nothing, because
    /// <c>SaveProtectionState</c> rewrites it from the live protect rules on every save, which
    /// makes it a mirror rather than a second source of truth: a folder the user unprotects here
    /// leaves both, and TryAdd can only ever re-add what the mirror still lists.
    /// </para>
    /// </remarks>
    public void MigrateToCurrentVersion()
    {
        foreach (var folder in ProtectedFolderPaths)
            FolderProtectionRules.TryAdd(folder, true);

        // Read before migrating: a list that already existed came from a build with layouts, and its legacy
        // fields are only a mirror (possibly stale after a hand edit), so they are rewritten from it. On the first
        // migration the legacy fields are the source and are left exactly as they are.
        var hadLayouts = CategoryLayouts is not null;
        MigrateRaceSplit();
        MigrateCategoryLayouts();
        if (hadLayouts)
            SyncLegacyLayoutFields();

        Version = CurrentVersion;
    }
}

/// <summary>One saved custom workbook category. A plain class so any config serializer can read it.</summary>
public sealed class WorkbookCustomCode
{
    public int Code { get; set; }

    public string Folder { get; set; } = string.Empty;
}

/// <summary>
/// One category whose layout differs from Recommended. A plain class of strings so any config serializer reads it:
/// <see cref="Category"/> and <see cref="Creator"/> are enum member names, <see cref="Splits"/> the
/// <c>LayoutSplits</c> member names in folder-depth order. <see cref="Creator"/> null follows Group by.
/// <see cref="Splits"/> has no initializer on purpose: missing or null in a hand-edited file means "Recommended's
/// splits for this category", while an empty list means "all off".
/// </summary>
public sealed class CategoryLayoutEntry
{
    public string Category { get; set; } = string.Empty;

    public string Folder { get; set; } = string.Empty;

    public string? Creator { get; set; }

    public List<string>? Splits { get; set; }
}

/// <summary>One saved Sort keyword rule. A plain class so any config serializer can read it.</summary>
public sealed class SortRuleEntry
{
    public string Text { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;
}
