using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Penumbra.Api.Helpers;
using Penumbra.Api.IpcSubscribers;
using PenumbraOrganizer.Core.Classification;
using PenumbraOrganizer.Core.Models;
using PenumbraOrganizer.Core.Services;
using PenumbraOrganizer.Plugin.Organizer.Workbook;
using PenumbraOrganizer.Plugin.LibrarySearch;
using PenumbraOrganizer.Plugin.LibraryWork;
using PenumbraOrganizer.Plugin.Organizer.Classification;
using PenumbraOrganizer.Plugin.Organizer.NpcNames;
using PenumbraOrganizer.Plugin.Windows;

namespace PenumbraOrganizer.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;

    // The Item sheet lookup for the Weapon Job split, created on first use and kept, so its index is built once per
    // session (lazily, on the scan's background thread). Null DataManager (never in game) means no lookup.
    private LuminaItemJobLookup? _itemJobLookup;

    private IItemJobLookup? ItemJobLookup =>
        DataManager is null ? null : _itemJobLookup ??= new LuminaItemJobLookup(DataManager);

    private const string CommandName = "/porganizer";

    public readonly WindowSystem WindowSystem = new("Penumbra Organizer");

    private readonly MainWindow _mainWindow;
    private readonly Windows.FirstRunWindow _firstRunWindow;

    internal readonly Penumbra.Api.IpcSubscribers.GetModListAdapter GetModListAdapterIpc;
    internal readonly Penumbra.Api.IpcSubscribers.SetModPath SetModPathIpc;
    internal readonly Organizer.Operations.OperationController OperationController;
    public Organizer.Operations.ActiveCollectionReader ActiveCollectionReader { get; }
    public readonly Organizer.OrganizerState OrganizerState = new();
    public LibrarySearch.ChangedItemIndex? LibraryIndex { get; private set; }
    public string? LibraryIndexError { get; private set; }

    internal void SetLibraryIndex(LibrarySearch.ChangedItemIndex index)
    {
        LibraryIndex = index;
        LibraryIndexError = null;
    }
    internal Configuration Config = null!;

    /// <summary>
    /// The shipped body labels, loaded once. Only the pre-scan fallback so the Body priority section
    /// is usable on a fresh load; after a scan the published snapshot on OrganizerState always wins.
    /// </summary>
    public IReadOnlyList<string> BundledBodyLabels { get; }
    private readonly WorkbookService _workbookService;
    private readonly HttpClient _npcHttpClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(15),
    };
    private readonly Organizer.NpcNames.NpcNameRefreshService _npcNameRefreshService;

    internal ModEventEpoch ModEvents { get; } = new();
    internal LibraryWorkCoordinator<LibraryWork.Pure.ScanSeed, Organizer.OrganizerModRow> ScanWork { get; }
    internal LibraryWorkCoordinator<LibraryWork.Pure.IndexSeed, LibrarySearch.IndexedMod> IndexWork { get; }

    internal Organizer.NewMods.NewModTracker NewModTracker { get; } = new();
    internal Organizer.NewMods.NewModSortPipeline NewModPipeline { get; }
    private bool _newModFaulted;
    private DateTimeOffset _nextSeedAttempt = DateTimeOffset.MinValue;

    private readonly EventSubscriber<string> _modAdded;
    private readonly EventSubscriber<string> _modDeleted;
    private readonly EventSubscriber<string, string> _modMoved;
    private readonly EventSubscriber<string, bool> _modDirectoryChanged;
    private readonly EventSubscriber _penumbraDisposed;

    public Plugin()
    {
        // No saved config is a first install: it starts on the Recommended layout. A saved one is migrated below,
        // so an existing user's folders do not move on update. Caveat: GetPluginConfig() also returns null after
        // a config wipe, a reinstall that removed the file, or a file that failed to deserialize; that user gets
        // Recommended too, and the next Sort proposes moving most of the library (see Configuration.CreateFresh).
        Config = PluginInterface.GetPluginConfig() as Configuration ?? Configuration.CreateFresh();
        BundledBodyLabels =
            [.. Organizer.BodyTypes.BodyTypeListStore.LoadForMatching(PluginInterface.ConfigDirectory.FullName)
                .Document.Bodies.Select(b => b.Label)];
        // Before anything reads the folder rules: a v1 file carries its protected folders in the
        // legacy field, and a scan that ran first would see no rules at all and unprotect them.
        Config.MigrateToCurrentVersion();
        // Before any scan can publish: ReplaceScanAtomically derives each row's protection from the policy.
        OrganizerState.SetToolPolicy(Config.ToolPolicy);

        // The window reads Config in its constructor, so it cannot be built before the config is
        // loaded and migrated.
        _mainWindow = new MainWindow(this);
        WindowSystem.AddWindow(_mainWindow);

        // A config written before 0.6.0 has no FirstRunTutorialSeen, so it reads false and an
        // upgrading user gets the walkthrough once. That is intended - see Configuration's remarks.
        _firstRunWindow = new Windows.FirstRunWindow(IsPenumbraAvailable, MarkFirstRunSeen);
        WindowSystem.AddWindow(_firstRunWindow);

        // Offered when the main window opens, not when the plugin loads. Re-checked every open
        // rather than latched, so the Penumbra-unavailable path can offer it again next time.
        _mainWindow.Opened = () =>
        {
            // The IsOpen guard matters: Start() rebuilds the step machine, so without it a user who
            // closes and reopens the MAIN window mid-walkthrough silently drops back to step one.
            if (!Config.FirstRunTutorialSeen && !_firstRunWindow.IsOpen)
                _firstRunWindow.Start();
        };
        // The Help tab's reopen button. Deliberately ignores the flag and never clears it.
        _mainWindow.ShowWalkthrough = _firstRunWindow.Start;
        _mainWindow.TutorialHighlight = () => _firstRunWindow.CurrentHighlight;

        // Runs here, before ScanWork or IndexWork exist and so before any library work can be
        // admitted, because a scan or index build that read the lists first would see the
        // pre-migration layout. Returns a warning rather than throwing: a failed rename must not
        // take the whole plugin down.
        var migrationWarning = Organizer.NpcNames.NpcNameListStore.MigrateLegacyList(
            PluginInterface.ConfigDirectory.FullName);
        if (migrationWarning is not null)
            Log.Warning(migrationWarning);

        GetModListAdapterIpc = new Penumbra.Api.IpcSubscribers.GetModListAdapter(PluginInterface);
        SetModPathIpc = new Penumbra.Api.IpcSubscribers.SetModPath(PluginInterface);
        var operationsAdapter = new Organizer.Operations.PenumbraOperationsAdapter(PluginInterface);
        ActiveCollectionReader = new Organizer.Operations.ActiveCollectionReader(PluginInterface);
        var operationsDiagnosticsSink = new Organizer.Operations.FileDiagnosticsSink(
            Organizer.Operations.OperationBundlePaths.DiagnosticsLogPath(OperationsRoot));
        OperationController = new Organizer.Operations.OperationController(
            operationsAdapter, new Organizer.Operations.StopwatchElapsedTimeSource(),
            operationsDiagnosticsSink, TimeSpan.FromMilliseconds(2), OperationsRoot,
            // Late-bound on purpose: the delegate reads the coordinator property at invoke time,
            // never at construction. OperationController is constructed before ScanWork and
            // IndexWork are assigned, and no admission check can run during the constructor - but
            // the null guard makes that ordering a non-issue rather than an invariant to remember.
            externalActivityGate: () => ScanWork is null || IndexWork is null
                ? null
                : LibraryWork.LibraryActivityGate.Reason(ScanWork.State, IndexWork.State));
        ScanWork = new LibraryWorkCoordinator<LibraryWork.Pure.ScanSeed, Organizer.OrganizerModRow>(
            () => ModEvents.Current,
            () => Framework.IsInFrameworkUpdateThread,
            logWarning: message => Log.Warning(message),
            logInfo: message => Log.Information(message));
        IndexWork = new LibraryWorkCoordinator<LibraryWork.Pure.IndexSeed, LibrarySearch.IndexedMod>(
            () => ModEvents.Current,
            () => Framework.IsInFrameworkUpdateThread,
            logWarning: message => Log.Warning(message),
            logInfo: message => Log.Information(message));
        var discoveredRecovery = Organizer.Operations.OperationBundleDiscovery.RunStartupDiscovery(OperationsRoot);
        OperationController.RegisterDiscoveredRecovery(discoveredRecovery);
        try
        {
            Organizer.Operations.OperationBundleRetention.RunRetentionPass(OperationsRoot, DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Operation bundle retention failed; plugin startup will continue.");
        }
        _workbookService = new WorkbookService(new Organizer.PluginLogAdapter<WorkbookService>(Log));
        _npcHttpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "PenumbraOrganizer.Plugin/1.0 (+https://github.com/monstersghost/PenumbraOrganizer.Plugin)");
        _npcNameRefreshService = new Organizer.NpcNames.NpcNameRefreshService(
            new Organizer.NpcNames.NpcWikiScraper(_npcHttpClient));

        NewModPipeline = new Organizer.NewMods.NewModSortPipeline(
            new Organizer.NewMods.PluginNewModHost(this, _mainWindow, SendChat));
        // Their own windows, so they show with the main window closed. Each opens and closes itself
        // from the pipeline's state; their buttons only record answers for OnFrameworkUpdate.
        WindowSystem.AddWindow(new Windows.NewModPopup(NewModPipeline, Config, SaveConfig, _mainWindow.OpenOnProtect));
        WindowSystem.AddWindow(new Windows.SortConfirmWindow(NewModPipeline));

        // Observe live changes. SetModPath is now reached only through the operation engine
        // (StartApplyOperation/StartRestoreOperation -> OperationController -> PathMutationOperation),
        // gated on OrganizerState.Validate() showing no issues.
        _modAdded = ModAdded.Subscriber(PluginInterface, dir =>
        {
            ModEvents.Increment();
            NewModTracker.EnqueueAdded(dir); // enqueue only: this callback is on an unknown thread
            _mainWindow.LogEvent($"Mod added: {dir}");
        });
        _modDeleted = ModDeleted.Subscriber(PluginInterface, dir =>
        {
            ModEvents.Increment();
            NewModTracker.EnqueueDeleted(dir);
            _mainWindow.LogEvent($"Mod deleted: {dir}");
        });
        _modMoved = ModMoved.Subscriber(PluginInterface, (oldDir, newDir) =>
        {
            ModEvents.Increment();
            NewModTracker.EnqueueMoved(oldDir, newDir);
            _mainWindow.LogEvent($"Mod moved: {oldDir} -> {newDir}");
        });
        _modDirectoryChanged = ModDirectoryChanged.Subscriber(PluginInterface, (dir, locked) =>
        {
            ModEvents.Increment();
            NewModTracker.EnqueueDirectoryChanged();
            _mainWindow.LogEvent($"Mod directory changed: {dir}");
        });
        // Penumbra's own docs for GetChangedItemAdapterDictionary say to clear it on Disposed, so a
        // run holding one across this event is working from storage that is no longer valid.
        _penumbraDisposed = Disposed.Subscriber(PluginInterface, () =>
        {
            ModEvents.Increment();
            NewModTracker.EnqueueDisposed();
            _mainWindow.LogEvent("Penumbra unloaded.");
        });

        Framework.Update += OnFrameworkUpdate;

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Toggle the Penumbra Organizer window. Chat subcommands are switched off for now.",
        });

        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        // No separate settings window; the installer's config button opens the main window.
        PluginInterface.UiBuilder.OpenConfigUi += ToggleMainUi;

        Log.Information($"Penumbra Organizer (MVP) {typeof(Plugin).Assembly.GetName().Version?.ToString(4) ?? "unknown"} plugin loaded.");
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainUi;
        Framework.Update -= OnFrameworkUpdate;

        _modAdded.Dispose();
        _modDeleted.Dispose();
        _modMoved.Dispose();
        _modDirectoryChanged.Dispose();
        _penumbraDisposed.Dispose();

        ScanWork.Dispose();
        IndexWork.Dispose();

        WindowSystem.RemoveAllWindows();
        _mainWindow.Dispose();

        CommandManager.RemoveHandler(CommandName);
        _npcHttpClient.Dispose();
    }

    private const string CommandHelpLine =
        "Penumbra Organizer: /porganizer toggles the window. The sortnew and sortroot subcommands are switched off for now.";

    private const string CommandsDisabledLine =
        "Penumbra Organizer: /porganizer sortnew and sortroot are switched off for now. " +
        "Use the new-mods popup or the Sort tab instead.";

    private void OnCommand(string command, string args)
    {
        try
        {
            var parsed = Organizer.CommandParser.Parse(args);
            switch (parsed.Kind)
            {
                case Organizer.CommandKind.Toggle:
                    ToggleMainUi();
                    break;
                case Organizer.CommandKind.SortNew:
                case Organizer.CommandKind.SortRoot:
                    // Switched off for now: the chat commands did not behave in the first in-game
                    // test. The pipeline behind them stays; the popup's Sort now button still uses it.
                    SendChat(CommandsDisabledLine);
                    break;
                default:
                    SendChat(CommandHelpLine);
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Handling a chat command failed.");
            SendChat("Penumbra Organizer: that command failed. " + ex.Message);
        }
    }

    private void ToggleMainUi() => _mainWindow.Toggle();

    // Everything that must happen once new scan data is live, none of which can be rolled back.
    // Each is isolated: one failing must not skip the others, and none may fail the run - the data
    // is already published by the time this is called.
    internal void RunPostScanSideEffects()
    {
        try
        {
            RememberHeliosphereIdentifiers();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Remembering Heliosphere-managed mods after a scan failed; the scan itself succeeded.");
        }

        try
        {
            SaveProtectionState();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Saving protection state after a scan failed; the scan itself succeeded.");
        }

        try
        {
            NewModTracker.PublishScan(OrganizerState.Mods.Select(m => m.Identifier));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Recording scanned mods as known failed; the scan itself succeeded.");
        }

        try
        {
            _mainWindow.OnScanPublished();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Post-scan refresh failed; the scan itself succeeded.");
        }
    }

    private bool _completionWatcherFaulted;
    private Organizer.Operations.CompletionWatcher? _completionWatcherField;

    private Organizer.Operations.CompletionWatcher _completionWatcher =>
        _completionWatcherField ??= new Organizer.Operations.CompletionWatcher(TryStartPostOperationScan);

    // Quiet retry: a refusal here is normal (engine still busy) and is retried every frame, so it
    // must not log each time. An exception is logged once by the caller's latch and not retried.
    private bool TryStartPostOperationScan()
    {
        if (OperationController.AdmissionRejectionReason() is not null)
            return false;
        RunScan();
        return true;
    }

    private void SendChat(string message)
    {
        try
        {
            ChatGui.Print(message);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not print to chat.");
        }
    }

    // Framework thread only. Seeds the known set once Penumbra answers, turns a ready batch into an
    // eligibility-filtered offer, and advances the pipeline.
    private void UpdateNewModPipeline()
    {
        var now = DateTimeOffset.UtcNow;
        if (NewModTracker.NeedsSeed)
        {
            if (now < _nextSeedAttempt)
                return;

            _nextSeedAttempt = now.AddSeconds(5);
            try
            {
                using var seedList = GetModListAdapterIpc.Invoke();
                NewModTracker.Seed(seedList.Select(m => m.Identifier).ToList());
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Seeding known mods failed; will retry.");
                return;
            }
        }

        if (NewModTracker.TakeReady() is { Count: > 0 } batch)
        {
            var (eligible, held) = ClassifyNewMods(batch);
            if (eligible.Count == 0)
                Log.Information($"{batch.Count} new mods noticed; none would be moved by a root-only sort"
                    + (held.Total > 0
                        ? $" ({held.Heliosphere} Heliosphere and {held.Proteus} Proteus kept in place by their Protected mode)."
                        : "."));
            NewModPipeline.Offer(batch, eligible.Count, held);
        }

        NewModPipeline.Update(now);
    }

    // One mod-list read, no scan: which of these mods a root-only sort would actually move, and how many
    // new tool-managed mods the Protect tab's Protected mode keeps in place (told to the user, not moved).
    private (IReadOnlyList<Organizer.OrganizerModRow> Eligible, Organizer.NewMods.ToolHeldCounts Held) ClassifyNewMods(
        IReadOnlyCollection<string> batch)
    {
        var wanted = batch.ToHashSet(StringComparer.Ordinal);
        var candidates = new List<Organizer.NewMods.NewModCandidate>();
        using (var modList = GetModListAdapterIpc.Invoke())
        {
            foreach (var mod in modList.Where(m => wanted.Contains(m.Identifier)))
            {
                candidates.Add(new Organizer.NewMods.NewModCandidate(
                    mod.Identifier, mod.Name, mod.Author, mod.FullPath,
                    Organizer.NewMods.NewModEligibility.IsHeliosphere(
                        mod.Identifier, mod.ModPath, mod.Name, Config.KnownHeliosphereIdentifiers)));
            }
        }

        var policy = Config.ToolPolicy;
        var eligible = Organizer.NewMods.NewModEligibility.Filter(
            candidates, OrganizerState.ProtectedModIdentifiers.ToHashSet(StringComparer.Ordinal),
            OrganizerState.FolderProtectionRules, policy);
        return (eligible, Organizer.NewMods.NewModEligibility.ToolHeld(candidates, policy));
    }

    private bool _eventLogDrainFaulted;
    private bool _scanWorkFaulted;
    private bool _indexWorkFaulted;

    private void OnFrameworkUpdate(IFramework framework)
    {
        OperationController.Update(); // has its own internal exception boundary

        try
        {
            RecordOperationCompletionIfNew();
        }
        catch (Exception ex)
        {
            // Recording an outcome must never be able to break the operation that produced it, or
            // the diagnostics become a new failure mode for the thing they exist to explain.
            if (!_operationRecordFaulted)
            {
                _operationRecordFaulted = true;
                Log.Error(ex, "Recording an operation's outcome failed; the operation itself is unaffected.");
            }
        }

        // Before the CompletionWatcher: a completion seen this frame is handled by the pipeline
        // first, and the watcher's rescan follows in the same frame.
        try
        {
            UpdateNewModPipeline();
        }
        catch (Exception ex)
        {
            if (!_newModFaulted)
            {
                _newModFaulted = true;
                Log.Error(ex, "The new-mod pipeline failed; later frames will keep trying.");
            }
        }

        try
        {
            // Post-Apply/Restore rescan lives here, not in the window, so it also runs with the
            // window closed (automatic new-mod sorting depends on that).
            var opState = OperationController.State;
            _completionWatcher.Update(opState.CompletionGeneration, opState.Kind);
        }
        catch (Exception ex)
        {
            if (!_completionWatcherFaulted)
            {
                _completionWatcherFaulted = true;
                Log.Error(ex, "The post-operation rescan watcher failed.");
            }
        }

        // Each of these three gets its own try/catch and its own never-reset latch: they are
        // independent of one another, so one throwing must not skip or starve the others. A
        // coordinator that faults here is abandoned so its Phase returns to Idle and releases the
        // activity gate - without that, a coordinator stuck outside Idle would make
        // LibraryActivityGate.Reason non-null forever, permanently rejecting every gated action.
        try
        {
            _mainWindow.DrainEventLog();
        }
        catch (Exception ex)
        {
            if (!_eventLogDrainFaulted)
            {
                _eventLogDrainFaulted = true;
                Log.Error(ex, "Draining the event log failed; this frame's log lines were lost, " +
                    "the plugin remains usable, and later frames will keep trying.");
            }
        }

        try
        {
            ScanWork.Update();
        }
        catch (Exception ex)
        {
            ScanWork.AbandonRun($"Scan update threw: {ex.Message}");
            if (!_scanWorkFaulted)
            {
                _scanWorkFaulted = true;
                Log.Error(ex, "Scan work update failed; the in-flight scan (if any) was abandoned " +
                    "and Scan can be started again.");
            }
        }

        try
        {
            IndexWork.Update();
        }
        catch (Exception ex)
        {
            IndexWork.AbandonRun($"Index update threw: {ex.Message}");
            if (!_indexWorkFaulted)
            {
                _indexWorkFaulted = true;
                Log.Error(ex, "Search index work update failed; the in-flight build (if any) was " +
                    "abandoned and the index build can be started again.");
            }
        }
    }

    /// <summary>
    /// Starts a scan. Returns as soon as the Penumbra reads are done; classification and the
    /// per-mod disk walk run on a background thread and publish through ScanJob.Publish.
    /// Throws InvalidOperationException if any conflicting activity is running.
    /// </summary>
    public void RunScan()
    {
        // EnsureAdmitted is the state-authority plan's shared admission point: it consults
        // AdmissionRejectionReason, which covers an active operation, a pending recovery, a
        // starting operation, AND (via the Task 8 gate) the other library coordinator.
        EnsureAdmitted();
        ScanWork.Start(new ScanJob(
            this, PluginInterface.ConfigDirectory.FullName, UseScrapedNpcNameList,
            Config.KnownHeliosphereIdentifiers,
            // The Weapon Job split, read here on the framework thread: on, the scan classifies weapon-only mods as
            // Weapon and looks up their job; off, classification is what it always was.
            classifyWeapons: SortSelectionFactory.WeaponJobSplitFor(Config),
            itemJobLookup: ItemJobLookup,
            // The NPC title mode, read here on the framework thread and published with the rows.
            npcNameMatch: Config.NpcNameMatchEffective));
    }

    /// <summary>
    /// Best-effort scan for callers that must not fail if one cannot start right now - specifically
    /// the recovery-resolution paths, whose scan is a refresh after the fact, not a correctness
    /// requirement. Returns false and logs rather than throwing out of a committed recovery.
    /// </summary>
    internal bool TryRequestScan()
    {
        if (OperationController.AdmissionRejectionReason() is { } reason)
        {
            Log.Information($"Post-recovery scan skipped: {reason} Use Refresh mod list when it clears.");
            return false;
        }

        RunScan();
        return true;
    }

    /// <summary>
    /// Starts a Search index build. Same three-phase shape as RunScan; a failed or discarded run
    /// leaves the previous LibraryIndex untouched. Throws InvalidOperationException if a library run
    /// is already in flight.
    /// </summary>
    public void BuildChangedItemIndex()
    {
        EnsureAdmitted(); // same shared admission point as RunScan - see Task 9
        IndexWork.Start(new LibraryWork.IndexJob(this, PluginInterface.ConfigDirectory.FullName, UseScrapedNpcNameList));
    }

    /// <summary>
    /// Whether Penumbra's IPC answers right now.
    /// </summary>
    /// <remarks>
    /// Used only by the first-run walkthrough, to decide whether to run steps describing results the
    /// user would not see. ApiVersion is the cheapest subscriber to call and the one that says
    /// nothing about the mod list, so probing with it cannot disturb anything.
    /// </remarks>
    internal static bool IsPenumbraAvailable()
    {
        try
        {
            _ = new Penumbra.Api.IpcSubscribers.ApiVersion(PluginInterface).Invoke();
            return true;
        }
        catch (Exception)
        {
            // Any failure means "not usable right now", which is the only distinction that matters
            // here. Not logged: this is a normal state on a first run, not a fault.
            return false;
        }
    }

    /// <summary>
    /// Persists <see cref="Config"/> as it stands. For settings the UI edits in place, where there
    /// is no state to gather first - unlike <see cref="SaveProtectionState"/>, which snapshots
    /// OrganizerState into the config before writing.
    /// </summary>
    internal void SaveConfig() => PluginInterface.SavePluginConfig(Config);

    /// <summary>Pushes the saved tool modes into the organizer state and saves them.</summary>
    internal void ApplyToolPolicy()
    {
        OrganizerState.ChangeToolPolicy(Config.ToolPolicy);
        PluginInterface.SavePluginConfig(Config);
    }

    // Written the moment the walkthrough is dismissed rather than at shutdown: a crash before the
    // next clean exit would otherwise show it again, which is the failure users actually report.
    private void MarkFirstRunSeen()
    {
        if (Config.FirstRunTutorialSeen)
            return;

        Config.FirstRunTutorialSeen = true;
        SaveConfig();
    }

    internal void SaveProtectionState()
    {
        Config.ProtectedModIdentifiers = OrganizerState.ProtectedModIdentifiers.ToHashSet();
        Config.FolderProtectionRules = OrganizerState.FolderProtectionRules
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Config.ProtectedFolderPaths = OrganizerState.ProtectedFolders.ToHashSet(StringComparer.Ordinal);
        PluginInterface.SavePluginConfig(Config);
    }

    /// <summary>Penumbra's mod root, or null when Penumbra does not answer.</summary>
    internal string? ModDirectory
    {
        get
        {
            try
            {
                return new Penumbra.Api.IpcSubscribers.GetModDirectory(PluginInterface).Invoke();
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Could not read Penumbra's mod directory.");
                return null;
            }
        }
    }

    private Organizer.Collections.CollectionSettingsReader? _collectionSettingsReader;

    public Organizer.Collections.CollectionSettingsReader CollectionSettingsReader =>
        _collectionSettingsReader ??= new Organizer.Collections.CollectionSettingsReader(PluginInterface);

    private PenumbraInstallation BuildInstallation() => new(
        ConfigurationPath: string.Empty,
        ConfigDirectory: PenumbraConfigDirectory,
        ModRoot: ModDirectory ?? string.Empty,
        PluginAssemblyPath: null,
        PluginManifestPath: null,
        InstalledVersion: null,
        Confidence: DiscoveryConfidence.High,
        Evidence: [],
        Warnings: []);

    internal const string DefaultWorkbookFileName = "organizer-workbook.xlsx";

    internal string DefaultWorkbookFilePath => Path.Combine(PluginInterface.ConfigDirectory.FullName, DefaultWorkbookFileName);

    internal string ScrapedNpcNameListPath =>
        Organizer.NpcNames.NpcNameListStore.ScrapedListPath(PluginInterface.ConfigDirectory.FullName);

    /// <summary>
    /// The only place the scraped-list opt-in is resolved. Consumers get the conjunction of the
    /// compile-time feature gate and the config flag, never the config flag alone - greying out a
    /// checkbox enforces nothing, and a true left in config by testing or a hand edit would
    /// otherwise load the full list while the UI says the feature is off.
    /// </summary>
    internal bool UseScrapedNpcNameList =>
        Configuration.ScrapedNpcListFeatureEnabled && Config.UseScrapedNpcNameList;

    /// <summary>
    /// The curated NPC name list bundled with the plugin, and the default source for name matching.
    /// </summary>
    /// <remarks>
    /// Delegates to <see cref="Organizer.NpcNames.NpcNameListStore.ReadEmbeddedStaticList"/>, which
    /// is where the read now lives so the background library phase never names this type. Kept here
    /// because existing tests call it, and because this is where a reader looks for it.
    /// <para>
    /// public, not internal: this repo has no InternalsVisibleTo, so an internal accessor is
    /// unreachable from the test project.
    /// </para>
    /// </remarks>
    public static string ReadEmbeddedStaticNpcNameList() =>
        Organizer.NpcNames.NpcNameListStore.ReadEmbeddedStaticList();

    internal static string ReadEmbeddedNpcNameSeed()
    {
        var assembly = typeof(Plugin).Assembly;
        const string resourceName = "PenumbraOrganizer.Plugin.Organizer.NpcNames.npc-name-list-seed.json";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static readonly CreatorCanonicalizer WorkbookCanonicalizer = new();

    /// <summary>Why "As suggested by Sort" cannot be exported right now, or null when it can.</summary>
    internal string? SuggestedWorkbookUnavailableReason()
    {
        var labels = OrganizerState.BodyLabels ?? BundledBodyLabels;
        return Windows.WorkbookExportGate.SuggestedUnavailableReason(
            OrganizerState, Windows.SortSelectionFactory.FromConfig(Config, labels));
    }

    internal string ExportWorkbook(Organizer.Workbook.WorkbookExportMode mode, string destinationPath)
    {
        var staged = mode == Organizer.Workbook.WorkbookExportMode.AsSuggestedBySort;
        if (staged && SuggestedWorkbookUnavailableReason() is { } reason)
            throw new InvalidOperationException(reason);

        var request = new Organizer.Workbook.WorkbookExportRequest(
            Organizer.WorkbookAdapter.ToScanInventory(OrganizerState, BuildInstallation()),
            Organizer.WorkbookAdapter.ToProposals(OrganizerState, staged),
            mode,
            staged ? OrganizerState.SortFingerprint : null,
            Config.WorkbookCustomCodes.Select(c => new Organizer.Workbook.CustomCode(c.Code, c.Folder)).ToList(),
            Organizer.WorkbookAdapter.Leaves(OrganizerState, staged),
            Windows.SortSelectionFactory.PlacementFor(Config));

        // ClosedXML's SaveAs validates the file extension and rejects anything but
        // .xlsx/.xlsm/.xltx/.xltm, so the temp name must keep .xlsx as its actual extension -
        // "organizer-workbook.xlsx.tmp" fails, "organizer-workbook.tmp.xlsx" doesn't.
        var tempPath = Path.Combine(
            Path.GetDirectoryName(destinationPath)!,
            $"{Path.GetFileNameWithoutExtension(destinationPath)}.tmp{Path.GetExtension(destinationPath)}");
        try
        {
            var export = _workbookService.ExportAsync(request, tempPath, CancellationToken.None)
                .GetAwaiter().GetResult();
            try
            {
                File.Move(export.WorkbookPath, destinationPath, overwrite: true);
            }
            catch (IOException)
            {
                throw new IOException("The workbook could not be replaced; another program may be using it.");
            }
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }

        return destinationPath;
    }

    internal WorkbookImportResult ImportWorkbook(string workbookPath)
    {
        var inventory = Organizer.WorkbookAdapter.ToScanInventory(OrganizerState, BuildInstallation());
        var race = Organizer.RaceSplitOptions.FromConfig(Config);
        var placement = Windows.SortSelectionFactory.PlacementFor(Config);
        var rowsById = OrganizerState.Mods.ToDictionary(r => r.Identifier, StringComparer.Ordinal);
        var context = new Organizer.Workbook.WorkbookImportContext(
            id => rowsById.TryGetValue(id, out var row)
                ? Organizer.Workbook.WorkbookTokens.For(row, WorkbookCanonicalizer.Canonicalize, race, placement)
                : Organizer.Workbook.DestinationTokens.None,
            id => rowsById.TryGetValue(id, out var row)
                ? Organizer.WorkbookAdapter.SplitPath(row.CurrentPath).Leaf
                : string.Empty,
            placement);

        var result = _workbookService.ImportAsync(workbookPath, inventory, context, CancellationToken.None)
            .GetAwaiter().GetResult();
        var applied = Organizer.WorkbookAdapter.ApplyImportResult(OrganizerState, result);

        // An import that applied rows restaged paths and maybe protection, so the staged Sort is no longer
        // what the export would write. A rejected or empty import changes nothing and keeps it.
        if (applied.Rows > 0)
            OrganizerState.InvalidateSortFingerprint();

        return SaveCustomCodes(result, applied);
    }

    // An accepted import with a clean mapping table becomes the seed for the next export. The sheet still wins at
    // import; this is only so a re-export does not wipe the user's rows. Said in the result line.
    private WorkbookImportResult SaveCustomCodes(WorkbookImportResult result, Organizer.WorkbookAdapter.ImportApplyReport applied)
    {
        var summary = result.Summary;
        if (applied.NotStaged > 0)
            summary += $" {applied.NotStaged} move(s) could not be staged because the mod is protected.";

        if (result.CustomCodes is not null)
        {
            var before = Config.WorkbookCustomCodes
                .Select(c => new Organizer.Workbook.CustomCode(c.Code, c.Folder)).ToList();
            if (Organizer.Workbook.WorkbookSeed.Describe(before, result.CustomCodes) is { } message)
            {
                Config.WorkbookCustomCodes = result.CustomCodes
                    .Select(c => new WorkbookCustomCode { Code = c.Code, Folder = c.Folder }).ToList();
                SaveConfig();
                summary += $" {message}";
            }
        }

        return result with { Summary = summary };
    }

    internal async Task<Organizer.NpcNames.NpcNameRefreshResult> RefreshNpcNamesAsync(CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromMinutes(5)); // generous: NPCs alone can span 50+ pages
        // Writes to npc-name-list-scraped.json, never to the legacy npc-name-list.json: the scrape
        // is now the opt-in list beside the bundled one, not the name list itself.
        return await _npcNameRefreshService.RefreshAsync(
            ScrapedNpcNameListPath, ReadEmbeddedNpcNameSeed(), timeoutCts.Token);
    }

    internal string ExportReview()
    {
        var content = Organizer.OrganizerExportFormatter.Format(OrganizerState.Mods, OrganizerState.Validate(), OrganizerState.StagedBodyPriority, OrganizerState.LastSortSummary?.Rules);
        var path = Path.Combine(PluginInterface.ConfigDirectory.FullName, "organizer-export.txt");
        Directory.CreateDirectory(PluginInterface.ConfigDirectory.FullName);
        File.WriteAllText(path, content);
        return path;
    }

    internal IReadOnlyList<Organizer.RollbackSnapshot> LoadHistory() =>
        Organizer.RollbackHistory.Load(HistoryFilePath);

    internal void CreateBackup(string? label)
    {
        EnsureAdmitted();
        var currentMods = ReadCurrentMods();
        var snapshot = Organizer.RollbackHistory.CaptureSnapshot(currentMods, label, "Manual backup");
        Organizer.RollbackHistory.AppendSnapshot(HistoryFilePath, snapshot);
    }

    internal void DeleteHistorySnapshot(Guid id)
    {
        EnsureAdmitted();
        Organizer.RollbackHistory.DeleteSnapshot(HistoryFilePath, id);
    }

    private string HistoryFilePath => Path.Combine(PluginInterface.ConfigDirectory.FullName, "organizer-history.json");

    internal string OperationsRoot => Path.Combine(PluginInterface.ConfigDirectory.FullName, "operations");

    internal string TemplatesDirectory => Path.Combine(PluginInterface.ConfigDirectory.FullName, "templates");

    private Organizer.Templates.TemplateStore? _templateStore;

    internal Organizer.Templates.TemplateStore TemplateStore =>
        _templateStore ??= new Organizer.Templates.TemplateStore(TemplatesDirectory);

    // Penumbra's config dir is a sibling of this plugin's own under Dalamud's pluginConfigs
    // folder — no IPC exposes it (confirmed against the full Penumbra.Api 5.15.1 surface; see
    // the folder-cleanup design spec's Ground truth section).
    private static string PenumbraConfigDirectory =>
        Path.Combine(Directory.GetParent(PluginInterface.ConfigDirectory.FullName)!.FullName, "Penumbra");

    private static string OrganizationJsonPath =>
        Path.Combine(PenumbraConfigDirectory, "mod_filesystem", "organization.json");

    /// <summary>
    /// Penumbra's folder list, for seeding the template export screen. Null when the file cannot be
    /// read at all — export degrades to the folders derivable from mods and says so, because a
    /// folder holding no mods is invisible in the scan yet is exactly what an author wants to share.
    /// </summary>
    /// <summary>
    /// Adds this scan's Heliosphere-managed mods to the remembered set, so a later scan that cannot
    /// see their heliosphere.json still protects them. Saves only when something was actually added.
    /// </summary>
    private void RememberHeliosphereIdentifiers()
    {
        var added = false;
        foreach (var row in OrganizerState.Mods.Where(m => m.HeliosphereManaged))
            added |= Config.KnownHeliosphereIdentifiers.Add(row.Identifier);

        if (added)
            PluginInterface.SavePluginConfig(Config);
    }

    private bool _operationRecordFaulted;
    private long _lastRecordedCompletionGeneration;

    /// <summary>
    /// Writes a concluded operation's outcome to the Dalamud log and, for Apply, to the persisted
    /// summary the diagnostic dump reads.
    /// </summary>
    /// <remarks>
    /// Driven off <c>CompletionGeneration</c>, which the controller increments exactly once per
    /// operation reaching a terminal stage, so this fires once per operation rather than every frame
    /// a terminal stage stays visible.
    /// <para>
    /// Restore deliberately does NOT get a persisted summary here. Its summary carries a per-outcome
    /// breakdown (moved / unchanged / skipped uninstalled / relocated to root) that the state
    /// snapshot does not expose, and writing zeros into those fields would make the dump confidently
    /// wrong rather than merely silent. The lifecycle line below still covers Restore.
    /// </para>
    /// </remarks>
    private void RecordOperationCompletionIfNew()
    {
        var state = OperationController.State;
        if (state.CompletionGeneration == _lastRecordedCompletionGeneration)
            return;

        _lastRecordedCompletionGeneration = state.CompletionGeneration;

        if (state.Stage is not { } stage || state.Kind is not { } kind)
            return;

        Log.Information(Organizer.OperationOutcomeSummarizer.DescribeCompletion(
            kind, state.OperationId, stage,
            state.SuccessfulTargets, state.ProcessedTargets, state.TotalTargets, state.LastError));

        if (kind != Organizer.Operations.OperationType.Apply)
            return;

        Config.LastApply = Organizer.OperationOutcomeSummarizer.ToApplySummary(
            stage, state.SuccessfulTargets, state.ProcessedTargets, DateTimeOffset.Now);
        PluginInterface.SavePluginConfig(Config);
    }

    internal string? ReadOrganizationJsonOrNull()
    {
        try
        {
            return File.Exists(OrganizationJsonPath) ? File.ReadAllText(OrganizationJsonPath) : null;
        }
        catch (Exception exception)
        {
            Log.Warning($"Could not read organization.json for template export: {exception.Message}");
            return null;
        }
    }

    private string FolderBackupFilePath =>
        Path.Combine(PluginInterface.ConfigDirectory.FullName, "organizer-folder-backup.json");

    internal bool FolderBackupExists => File.Exists(FolderBackupFilePath);

    internal void StartApplyOperation()
    {
        var result = OperationController.TryStart(Organizer.Operations.OperationType.Apply, () =>
        {
            var validation = OrganizerState.Validate();
            if (validation.HasIssues)
                throw new InvalidOperationException("Cannot Apply while Validate() reports issues.");

            // Equivalence, not raw string equality - a path differing only by a transient " (N)"
            // duplicate marker (or Penumbra's own name-trimming) is the same persisted location -
            // moving it would be a no-op write that Penumbra reshuffles on the next reload anyway.
            var touchedRows = OrganizerState.Mods
                .Where(m => !m.Protected && !Organizer.PenumbraPathSemantics.AreEquivalent(m.CurrentPath, m.ProposedPath, m.Name))
                .ToList();

            var folderCollisions = Organizer.ApplyPlanner.FolderPathCollisions(touchedRows, ReadExistingOrganizationFolderPaths());
            if (folderCollisions.Count > 0)
                throw new InvalidOperationException(
                    "Cannot Apply: the proposed path for the following mods matches an existing (likely orphaned) " +
                    "folder entry in Penumbra's organization.json, which Penumbra's own SetModPath will reject: " +
                    $"{string.Join(", ", folderCollisions)}. Run Folder Cleanup on the Review Changes tab to prune " +
                    "orphaned folders, then try Apply again.");

            var currentMods = ReadCurrentMods();
            var snapshot = Organizer.RollbackHistory.CaptureSnapshot(currentMods, label: null, $"{touchedRows.Count} mods moved");
            Organizer.RollbackHistory.AppendSnapshot(HistoryFilePath, snapshot);

            // Logged at the point the snapshot lands, so a log and a rollback history can be lined
            // up against each other. Protected rows are already excluded from touchedRows above; the
            // count is recorded here because "how many did it intend to move" is the first question
            // asked when a tester reports something moved that should not have.
            Log.Information(
                $"[Apply] starting: {touchedRows.Count} mods to move, "
                + $"{OrganizerState.Mods.Count(m => m.Protected)} protected and excluded, "
                + $"snapshot={snapshot.Id:N}");

            var plan = Organizer.Operations.OperationPlanBuilder.BuildApplyPlan(touchedRows);
            var bundleDirectory = Organizer.Operations.OperationBundlePaths.BundleDirectory(OperationsRoot, active: true, plan.OperationId);
            Organizer.Operations.OperationPlanCodec.Save(Organizer.Operations.OperationBundlePaths.PlanPath(bundleDirectory), plan);
            Organizer.Operations.OperationSnapshotCodec.Save(Organizer.Operations.OperationBundlePaths.SnapshotPath(bundleDirectory), snapshot);

            return new Organizer.Operations.PreparedOperation(plan, snapshot.Id, bundleDirectory);
        });

        if (!result.Started)
            throw new InvalidOperationException(result.RejectionReason!);
    }

    internal void StartRestoreOperation(Guid snapshotId)
    {
        var result = OperationController.TryStart(Organizer.Operations.OperationType.Restore, () =>
        {
            var history = Organizer.RollbackHistory.Load(HistoryFilePath);
            var target = history.FirstOrDefault(s => s.Id == snapshotId)
                ?? throw new InvalidOperationException("Snapshot not found.");

            var currentMods = ReadCurrentMods();

            // Current protection state is deliberately never passed to BuildRestorePlan - unchanged
            // reasoning from the synchronous Restore() path (tester report, Bug 3).
            var restorePlan = Organizer.RollbackHistory.BuildRestorePlan(target, currentMods);
            var namedMoves = Organizer.Operations.OperationPlanBuilder.BuildNamedMoves(restorePlan.Moves, currentMods);
            var plan = Organizer.Operations.OperationPlanBuilder.BuildOperationPlan(Organizer.Operations.OperationType.Restore, namedMoves);

            var preRestoreLabel = target.Label ?? target.CreatedAt.ToString("u");
            var preRestoreSnapshot = Organizer.RollbackHistory.CaptureSnapshot(
                currentMods, label: null, autoDescription: $"Snapshot before restoring to \"{preRestoreLabel}\"");

            var resultSeed = new Organizer.Operations.RestoreResultSeed(
                target, restorePlan.UnchangedIdentifiers, restorePlan.SkippedUninstalledIdentifiers, restorePlan.RootRelocatedIdentifiers);

            var bundleDirectory = Organizer.Operations.OperationBundlePaths.BundleDirectory(OperationsRoot, active: true, plan.OperationId);
            Organizer.Operations.OperationPlanCodec.Save(Organizer.Operations.OperationBundlePaths.PlanPath(bundleDirectory), plan);
            Organizer.Operations.OperationSnapshotCodec.Save(Organizer.Operations.OperationBundlePaths.SnapshotPath(bundleDirectory), preRestoreSnapshot);
            Organizer.Operations.OperationRestoreResultSeedCodec.Save(
                Organizer.Operations.OperationBundlePaths.RestoreResultSeedPath(bundleDirectory), resultSeed);

            // Everything above is pure computation or a bundle-local write; only after all of it succeeds
            // does the operation become visible in the user-facing history file. This bounds the failure
            // window that can leave a "Snapshot before restoring..." entry with no accompanying restore
            // to failures below this line - a failure above can still leave partial bundle-local files
            // with no history entry and no active operation, which is accepted residue (see Task 1).
            Organizer.RollbackHistory.AppendSnapshot(HistoryFilePath, preRestoreSnapshot);

            return new Organizer.Operations.PreparedOperation(plan, preRestoreSnapshot.Id, bundleDirectory);
        });

        if (!result.Started)
            throw new InvalidOperationException(result.RejectionReason!);
    }

    internal void ResolveKeepCurrent()
    {
        OperationController.ResolveKeepCurrent();
        TryRequestScan();
    }

    internal void ResolveContinue()
    {
        EnsureAdmittedForRecoveryResolution();
        OperationController.ResolveContinue();
        // No RunScan() here, unlike ResolveKeepCurrent/AcceptAll - this starts a new async operation,
        // which is polled to completion exactly like an ordinary Apply/Restore already is (Task 6's
        // MainWindow wiring) - RunScan() belongs there, not at the moment the operation merely starts.
    }

    internal void ResolveRestorePreviousState()
    {
        EnsureAdmittedForRecoveryResolution();
        OperationController.ResolveRestorePreviousState();
    }

    internal void AcceptAllAndCloseInterruptedOperations()
    {
        OperationController.AcceptAllAndCloseInterruptedOperations();
        TryRequestScan();
    }

    internal void RequestCancellation() => OperationController.RequestCancellation();

    // Throws rather than returning the result, deliberately: MainWindow's handlers already catch
    // InvalidOperationException and surface the message via _lastError, so preserving the exception
    // keeps this a behaviour-preserving refactor. The structured OperationStartResult is available
    // for the UI to adopt later, when changing what the user sees is actually in scope.
    internal void EnsureAdmitted()
    {
        if (OperationController.AdmissionRejectionReason() is { } reason)
            throw new InvalidOperationException(reason);
    }

    // Recovery resolution is admitted despite _pendingRecovery - that is the state it exists to
    // clear. It must still be excluded by an in-flight operation or another starting caller.
    internal void EnsureAdmittedForRecoveryResolution()
    {
        if (OperationController.RecoveryResolutionRejectionReason() is { } reason)
            throw new InvalidOperationException(reason);
    }

    internal void ResolveOneMultiRootOperation(Guid operationId)
    {
        OperationController.ResolveOneMultiRootOperation(operationId);
        // Resolving one root can just as easily leave an ordinary single pending recovery (two roots
        // -> one) or a smaller blocked set (three roots -> two) as it can reach Idle (the last root
        // resolved) - in the first two outcomes CanScan is still false, so an unconditional RunScan()
        // would throw or record a misleading error while a recovery is still outstanding. Only scan
        // once recovery has actually cleared.
        if (!OperationController.State.RequiresRecovery)
            TryRequestScan();
    }

    // Read-only: computes what a Restore would do without capturing a snapshot or moving
    // anything, so the confirmation popup can show currently-protected/Heliosphere-managed mods
    // that will nevertheless move under this plan's Bug 3 fix, before the user commits to it.
    internal Organizer.RestorePlan PreviewRestore(Guid snapshotId)
    {
        var history = Organizer.RollbackHistory.Load(HistoryFilePath);
        var target = history.FirstOrDefault(s => s.Id == snapshotId)
            ?? throw new InvalidOperationException("Snapshot not found.");
        var currentMods = ReadCurrentMods();
        return Organizer.RollbackHistory.BuildRestorePlan(target, currentMods);
    }

    private List<Organizer.LiveMod> ReadCurrentMods()
    {
        using var modList = GetModListAdapterIpc.Invoke();
        return modList.Select(mod => new Organizer.LiveMod(
                mod.Identifier,
                mod.Name,
                mod.FullPath,
                Organizer.HeliosphereDetector.IsHeliosphereManaged(mod.Identifier, mod.ModPath)))
            .ToList();
    }

    internal void ProtectAndSkipBlockingMods()
    {
        var rowsById = OrganizerState.Mods.ToDictionary(m => m.Identifier);
        foreach (var identifier in Organizer.ApplyPlanner.BlockingIdentifiers(OrganizerState.Validate()))
        {
            if (!rowsById.TryGetValue(identifier, out var mod))
                continue;
            OrganizerState.AssignManual(identifier, mod.CurrentPath);
            OrganizerState.SetProtected(identifier, true);
        }
        SaveProtectionState();
    }

    internal Organizer.FolderDetectionResult DetectOrphanedFolders()
    {
        // Before any scan, the occupied set would be empty and every real folder would look
        // orphaned — an active false positive. Distinct from "scanned, zero mods", which must
        // detect normally (an empty library is where everything may legitimately be orphaned).
        if (!OrganizerState.HasScanned)
            return new Organizer.FolderDetectionResult([], [], Organizer.FolderDetectionStatus.NotScanned);

        if (!File.Exists(OrganizationJsonPath))
            return new Organizer.FolderDetectionResult([], [], Organizer.FolderDetectionStatus.FileMissing);

        var parse = Organizer.OrganizationJsonCodec.Parse(File.ReadAllText(OrganizationJsonPath));
        if (parse.Status == Organizer.OrganizationJsonParseStatus.MalformedJson)
        {
            Log.Warning("organization.json is not valid JSON; folder cleanup unavailable.");
            return new Organizer.FolderDetectionResult([], [], Organizer.FolderDetectionStatus.MalformedJson);
        }

        if (parse.Status == Organizer.OrganizationJsonParseStatus.UnsupportedVersion)
        {
            Log.Warning("organization.json has an unsupported Version; folder cleanup unavailable.");
            return new Organizer.FolderDetectionResult([], [], Organizer.FolderDetectionStatus.UnsupportedVersion);
        }

        // Advisory list: last-scan occupancy is acceptable here — the write path re-derives
        // occupancy from a fresh IPC read and is the enforcement point.
        var occupied = OccupiedFolders(OrganizerState.Mods.Select(m => m.CurrentPath));
        var (plain, customized) = Organizer.OrganizationCleanupPlanner.DetectOrphaned(parse.Data!, occupied);
        return new Organizer.FolderDetectionResult(plain, customized, Organizer.FolderDetectionStatus.Detected);
    }

    internal Organizer.FolderCleanupResult CleanUpFolders(IReadOnlySet<string> selectedPaths)
    {
        EnsureAdmitted();
        // Fresh IPC read at write time — OrganizerState is only as fresh as the last scan and
        // can't see mods moved via Penumbra's own UI since then. Deliberately NOT RunScan(),
        // which would reset every ProposedPath and wipe staged sort proposals. If this throws
        // (Penumbra unavailable), nothing has been written: a clean abort surfaced by the
        // caller's error handling.
        using var modList = GetModListAdapterIpc.Invoke();
        var occupied = OccupiedFolders(modList.Select(m => m.FullPath));

        var result = Organizer.FolderCleanupExecutor.Execute(
            OrganizationJsonPath, FolderBackupFilePath, selectedPaths, occupied);

        Config.LastFolderCleanup = new Organizer.FolderCleanupOperationSummary(
            DateTimeOffset.Now, result.Status, result.Pruned.Count, result.SkippedStale.Count);
        PluginInterface.SavePluginConfig(Config);

        return result;
    }

    internal Organizer.FolderRollbackResult RollbackFolderCleanup()
    {
        EnsureAdmitted();
        var result = Organizer.FolderCleanupExecutor.ExecuteRollback(OrganizationJsonPath, FolderBackupFilePath);

        Config.LastFolderCleanupRollback = new Organizer.FolderCleanupRollbackOperationSummary(DateTimeOffset.Now, result.Status);
        PluginInterface.SavePluginConfig(Config);

        return result;
    }

    private static HashSet<string> OccupiedFolders(IEnumerable<string> fullPaths) =>
        fullPaths
            .Select(Organizer.OrganizationCleanupPlanner.GetVirtualParent)
            .Where(parent => parent is not null)
            .Select(parent => parent!)
            .ToHashSet(StringComparer.Ordinal);

    // Best-effort: a missing or unparseable organization.json means "no known folders to collide
    // with", not a reason to block Apply - Folder Cleanup already surfaces those failure modes
    // on its own tab.
    private static IReadOnlySet<string> ReadExistingOrganizationFolderPaths()
    {
        if (!File.Exists(OrganizationJsonPath))
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var parse = Organizer.OrganizationJsonCodec.Parse(File.ReadAllText(OrganizationJsonPath));
        return parse.Data is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(parse.Data.Folders.Keys, StringComparer.OrdinalIgnoreCase);
    }
}
