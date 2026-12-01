namespace PenumbraOrganizer.Plugin.Windows;

/// <summary>
/// The topics a control is intended to show as a tooltip. Hand-maintained: adding a
/// <c>Help.Tooltip</c> call means adding the topic here too. See the comment on
/// <c>EveryTopicWithAShort_IsDeclaredAsUsedByAControl</c> for what this does and does not prove.
/// </summary>
/// <remarks>
/// public because the test project reads it and this repo has no <c>InternalsVisibleTo</c>.
/// </remarks>
public static class HelpTopicUsage
{
    // In tab order, matching the order the controls are drawn.
    public static IReadOnlyList<HelpTopic> ReferencedByControls { get; } =
    [
        // Scan - MainWindow.ScanTab.cs
        HelpTopics.ScanRefreshModList,
        HelpTopics.ScanEventLog,

        // Scan's Unused mods section - UnusedModsSection.cs
        HelpTopics.UnusedCheck,
        HelpTopics.UnusedMove,
        HelpTopics.UnusedProtectFolder,

        // Protect - MainWindow.ProtectTab.cs
        HelpTopics.ProtectToggleAll,
        HelpTopics.ProtectHeliosphereMode,
        HelpTopics.ProtectProteusMode,
        HelpTopics.ProtectSortInsideFolders,
        HelpTopics.ProtectProteusManagedRoot,
        HelpTopics.ProtectProteusNote,
        HelpTopics.ProtectFolders,
        HelpTopics.ProtectFolderUnprotectContents,
        HelpTopics.ProtectFolderRuleCycle,
        HelpTopics.ProtectMods,
        HelpTopics.ProtectHeliosphereNote,
        HelpTopics.ProtectStrandedAtRoot,

        // Sort - SortPanel.cs and MainWindow.SortTab.cs
        HelpTopics.SortGrouping,
        HelpTopics.SortMode,
        HelpTopics.SortCategoryList,
        HelpTopics.SortCategoryFolder,
        HelpTopics.SortCreatorFolder,
        HelpTopics.SortSplits,
        HelpTopics.SortExamplePath,
        HelpTopics.SortSelectAll,
        HelpTopics.SortResetLayout,
        HelpTopics.SortNpcNameMatch,
        HelpTopics.SortSplitGear,
        HelpTopics.SortSharedHandsFeet,
        HelpTopics.SortSplitNpc,
        HelpTopics.SortSplitHair,
        HelpTopics.SortSplitHairByRace,
        HelpTopics.SortRules,
        HelpTopics.SortRaceSplit,
        HelpTopics.SortRaceRows,
        HelpTopics.SortMultiRace,
        HelpTopics.SortRacePriority,
        HelpTopics.SortSplitEmotes,
        HelpTopics.SortSplitWeaponJob,
        HelpTopics.SortSplitGearBody,
        HelpTopics.SortSplitBodyMods,
        HelpTopics.SortFirstChoiceBody,
        HelpTopics.SortCheckCollection,
        HelpTopics.SortBodyPriority,
        HelpTopics.SortPriorityRace,
        HelpTopics.SortMidlanderFallback,
        HelpTopics.SortButton,
        HelpTopics.SortWhatToSort,
        HelpTopics.SortScopeLine,
        HelpTopics.NewModsBanner,
        HelpTopics.NewModsPopupDontShow,
        HelpTopics.NewModsConfirm,
        HelpTopics.SortNewModAction,
        HelpTopics.SortShowNewModPopup,
        HelpTopics.SortHelpButton,
        HelpTopics.SortScrapedNpcList,
        HelpTopics.SortImportWorkbook,
        HelpTopics.SortManualAssign,
        HelpTopics.SortRefreshNpcList,

        // Templates - MainWindow.TemplatesTab.cs
        HelpTopics.TemplatesRefreshList,
        HelpTopics.TemplatesOpenFolder,
        HelpTopics.TemplatesImportFile,
        HelpTopics.TemplatesPreview,
        HelpTopics.TemplatesApply,

        // Templates - MainWindow.TemplatesExport.cs
        HelpTopics.TemplatesExport,
        HelpTopics.TemplatesExportName,
        HelpTopics.TemplatesExportFallback,
        HelpTopics.TemplatesExportFolders,
        HelpTopics.TemplatesExportSearch,
        HelpTopics.TemplatesExportSave,
        HelpTopics.TemplatesExportShareCode,

        // Review Changes - MainWindow.ReviewTab.cs
        HelpTopics.ReviewApply,
        HelpTopics.ReviewExport,
        HelpTopics.ReviewShowConfigFile,
        HelpTopics.ReviewDiagnosticDump,
        HelpTopics.ReviewDiagnostics,
        HelpTopics.ReviewFailedMods,
        HelpTopics.ReviewWorkbookDestinations,
        HelpTopics.ReviewExportWorkbook,
        HelpTopics.ReviewProtectAndSkip,
        HelpTopics.ReviewRereadOrganizationJson,
        HelpTopics.ReviewCleanUpFolders,
        HelpTopics.ReviewRollbackFolderCleanup,

        // History - MainWindow.HistoryTab.cs
        HelpTopics.HistoryCreateBackup,
        HelpTopics.HistoryRestore,
        HelpTopics.HistoryDeleteSnapshot,

        // Search - MainWindow.SearchTab.cs
        HelpTopics.SearchBuildIndex,
        HelpTopics.SearchNameFilter,
        HelpTopics.SearchItemFilter,
        HelpTopics.SearchCategories,
        HelpTopics.SearchSlots,

        // Recovery panel - MainWindow.Recovery.cs, above the tab bar
        HelpTopics.RecoveryKeepCurrent,
        HelpTopics.RecoveryContinue,
        HelpTopics.RecoveryRestorePrevious,
        HelpTopics.RecoveryKeepCurrentOne,
        HelpTopics.RecoveryCloseAll,
    ];
}
