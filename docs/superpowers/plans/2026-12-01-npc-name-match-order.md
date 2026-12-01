# NPC Name Match Order Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add an `NpcNameMatch` setting (`First` / `AfterContent` / `Off`, default `AfterContent`) so content evidence beats the NPC title match.

**Architecture:** `ModTypeClassifier.Classify` takes the mode; the old structural body becomes `ClassifyStructural` and the name rule is applied before it (`First`) or after it (`AfterContent`). The mode flows Configuration -> `ScanJob` -> `ScanProcessor` -> `Classify`, and is published with the rows (`OrganizerState.NpcNameMatchByScan`) so the Sort tab can say "Scan again" when the selected mode differs from the one that produced the rows.

**Tech Stack:** C# / .NET (net10.0-windows), Dalamud ImGui, xUnit. Spec: `docs/superpowers/specs/2026-12-01-npc-name-match-order-design.md`.

## Global Constraints

- All paths are relative to `C:\Repo\PenumbraOrganizer.Plugin\`. Production code is in `PenumbraOrganizer.Plugin\`, tests in `PenumbraOrganizer.Plugin.Tests\`.
- No `InternalsVisibleTo`: types the tests touch must be `public`.
- Edit with `C:\Python314\python.exe -I` scripts or the Edit tool; preserve CRLF line endings.
- Commit message ends with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Run tests with `dotnet test --nologo -v q` from the repo root; rebuild Debug (`dotnet build -c Debug --nologo -v q`) at the end (the user loads `bin\Debug`).
- `ModCategory` is external (`PenumbraOrganizer.Core.Classification`) and cannot be extended.
- Do not touch library search (`ClassifyKeyFacet`, `MatchedByNpcNameHeuristic`).
- The Child key string `Customization: Elezen Female (Child) Face 201`, the NPC-suffix key `Smallclothes (NPC, 9903-1, Body)` and the skin keys `Customization: Midlander Female Skin Textures` are taken from the existing tests.

---

### Task 1: The mode and the classifier

**Files:**
- Create: `PenumbraOrganizer.Plugin/Organizer/Classification/NpcNameMatchMode.cs`
- Modify: `PenumbraOrganizer.Plugin/Organizer/Classification/ModTypeClassifier.cs:287-357`
- Test: `PenumbraOrganizer.Plugin.Tests/Organizer/Classification/ModTypeClassifierTests.cs`

**Interfaces:**
- Produces: `public enum NpcNameMatchMode { First = 0, AfterContent = 1, Off = 2 }` in namespace `PenumbraOrganizer.Plugin.Organizer.Classification`.
- Produces: `ModTypeClassifier.Classify(string modName, IEnumerable<string> changedItemKeys, NpcNameMatcher npcNameMatcher, NpcNameMatchMode nameMatch = NpcNameMatchMode.AfterContent)`.

- [ ] **Step 1: Pin the four name-first tests to `First`**

In `ModTypeClassifierTests.cs`, add `, NpcNameMatchMode.First` as the last argument of the `Classify` call in `Classify_NameMatchOverridesCustomizationFace` (line ~304), `Classify_NameMatchOverridesGear` (~320), `Classify_NameMatchOverridesSmallclothesPlaceholder` (~332) and `Classify_NameMatchOverridesStructuralNpcSuffix` (~344). For example:

```csharp
var result = ModTypeClassifier.Classify(
    "Slightly Better Alphinaud", ["Didact's Coat (696-1)"], matcher, NpcNameMatchMode.First);
```

(`Classify_EmptyChangedItemsStillChecksName` passes under every mode that is not `Off`, with the default `AfterContent`; leave it.)

- [ ] **Step 2: Write the failing AfterContent and Off tests**

Append to `ModTypeClassifierTests` (before the closing brace of the class; the `ClassifyKeyFacet` tests at the end may stay where they are, put these after `Classify_NoNameMatch_StructuralClassificationUnaffected`):

```csharp
    // --- NPC name match order (NpcNameMatchMode) ---

    private const string ChildKey = "Customization: Elezen Female (Child) Face 201";
    private const string NpcSuffixKey = "Smallclothes (NPC, 9903-1, Body)";
    private const string SkinKey = "Customization: Midlander Female Skin Textures";
    private const string FaceKey = "Customization: Miqo'te Female Face 201";
    private const string HairKey = "Customization: Miqo'te Female Hair 115";
    private const string BodyKey = "Customization: Miqo'te Female Tail 3";

    private static readonly NpcNameMatcher RoseGardenBoss = new([], [], ["Rose Garden"]);
    private static readonly NpcNameMatcher ZenosNpc = new(["Zenos"], [], []);

    private static ClassificationResult After(string name, NpcNameMatcher matcher, params string[] keys) =>
        ModTypeClassifier.Classify(name, keys, matcher, NpcNameMatchMode.AfterContent);

    [Fact] // The reported bug: a gear mod titled like a boss must stay Gear.
    public void AfterContent_GearBeatsTheName()
    {
        var result = After("[Prise] Rose Garden", RoseGardenBoss, "Didact's Coat (696-1)");

        Assert.Equal(ModCategory.Gear, result.Category);
        Assert.Null(result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Theory]
    [InlineData(FaceKey, ModCategory.Face)]
    [InlineData(HairKey, ModCategory.Hair)]
    [InlineData(BodyKey, ModCategory.Body)]
    public void AfterContent_FaceHairBodyBeatTheName(string key, ModCategory expected)
    {
        var result = After("Zenos Redesign", ZenosNpc, key);

        Assert.Equal(expected, result.Category);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Fact]
    public void AfterContent_SmallclothesPlaceholderStaysBody()
    {
        var result = After("Titania Smallclothes Replacer", new NpcNameMatcher([], [], ["Titania"]), "Smallclothes");

        Assert.Equal(ModCategory.Body, result.Category);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Fact] // Face wins over Skin inside the customization pass, so the name is never asked.
    public void AfterContent_SkinPlusFace_IsFace()
    {
        var result = After("Zenos Redesign", ZenosNpc, SkinKey, FaceKey);

        Assert.Equal(ModCategory.Face, result.Category);
    }

    [Fact] // Skin-only is the weakest evidence: a matching title wins.
    public void AfterContent_SkinOnlyWithMatchingTitle_IsNpcByName()
    {
        var result = After("Zenos Skin", ZenosNpc, SkinKey);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal("NPCs", result.SubCategory);
        Assert.Equal(ClassificationSource.NameHeuristic, result.Source);
    }

    [Fact] // A title miss keeps the structural Skin result (not Unknown).
    public void AfterContent_SkinOnlyWithNoMatch_StaysSkin()
    {
        var result = After("akako skin", ZenosNpc, SkinKey);

        Assert.Equal(ModCategory.Skin, result.Category);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Theory]
    [InlineData("Icon: 42992")]
    [InlineData("Customization: Unknown")]
    public void AfterContent_UnknownEvidenceWithMatchingTitle_IsNpcByName(string key)
    {
        var result = After("Zenos Portrait", ZenosNpc, key);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal(ClassificationSource.NameHeuristic, result.Source);
    }

    [Fact]
    public void AfterContent_SkinPlusIconWithMatchingTitle_IsNpcByName()
    {
        var result = After("Zenos Skin", ZenosNpc, SkinKey, "Icon: 42992");

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal(ClassificationSource.NameHeuristic, result.Source);
    }

    [Fact]
    public void AfterContent_KeylessWithMatchingTitle_IsNpcByName()
    {
        var result = After("Zenos Portrait", ZenosNpc);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal("NPCs", result.SubCategory);
        Assert.Equal(ClassificationSource.NameHeuristic, result.Source);
    }

    [Fact]
    public void AfterContent_KeylessWithNoMatch_IsUnknown()
    {
        Assert.Equal(ClassificationResult.Unknown, After("higanbana [bibo]", ZenosNpc));
    }

    [Theory] // Both structural NPC routes: the name only refines the sub-category; the source stays Structural.
    [InlineData(NpcSuffixKey)]
    [InlineData(ChildKey)]
    public void AfterContent_StructuralNpc_TitleHitFillsTheSubCategory(string key)
    {
        var result = After("Rose Garden Redo", RoseGardenBoss, key);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal("Bosses", result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Theory]
    [InlineData(NpcSuffixKey)]
    [InlineData(ChildKey)]
    public void AfterContent_StructuralNpc_TitleMissLeavesTheSubCategoryNull(string key)
    {
        var result = After("Unrelated Title", RoseGardenBoss, key);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Null(result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Fact] // Gear already won the structural pass, so the NPC-suffix key and the title cannot take it.
    public void AfterContent_GearPlusNpcSuffix_StaysGear()
    {
        var result = After("Rose Garden Redo", RoseGardenBoss, "Didact's Coat (696-1)", NpcSuffixKey);

        Assert.Equal(ModCategory.Gear, result.Category);
        Assert.Null(result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Theory] // Off: names never classify and never refine. Assert all three fields.
    [InlineData(NpcSuffixKey)]
    [InlineData(ChildKey)]
    public void Off_StructuralNpcWithBossTitle_HasNoSubCategory(string key)
    {
        var result = ModTypeClassifier.Classify("Rose Garden Redo", [key], RoseGardenBoss, NpcNameMatchMode.Off);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Null(result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Fact]
    public void Off_SkinOnlyWithBossTitle_IsSkin()
    {
        var result = ModTypeClassifier.Classify("Rose Garden Skin", [SkinKey], RoseGardenBoss, NpcNameMatchMode.Off);

        Assert.Equal(ModCategory.Skin, result.Category);
        Assert.Null(result.SubCategory);
        Assert.Equal(ClassificationSource.Structural, result.Source);
    }

    [Fact]
    public void Off_KeylessWithBossTitle_IsUnknown()
    {
        var result = ModTypeClassifier.Classify("Rose Garden Portrait", [], RoseGardenBoss, NpcNameMatchMode.Off);

        Assert.Equal(ClassificationResult.Unknown, result);
    }

    [Fact] // First is today's behavior: the name beats Gear.
    public void First_NameBeatsGear()
    {
        var result = ModTypeClassifier.Classify(
            "[Prise] Rose Garden", ["Didact's Coat (696-1)"], RoseGardenBoss, NpcNameMatchMode.First);

        Assert.Equal(ModCategory.NPC, result.Category);
        Assert.Equal("Bosses", result.SubCategory);
        Assert.Equal(ClassificationSource.NameHeuristic, result.Source);
    }
```

- [ ] **Step 3: Run to verify failure**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ModTypeClassifierTests"`
Expected: build FAIL (`NpcNameMatchMode` does not exist).

- [ ] **Step 4: Create the enum**

Create `PenumbraOrganizer.Plugin/Organizer/Classification/NpcNameMatchMode.cs`:

```csharp
namespace PenumbraOrganizer.Plugin.Organizer.Classification;

/// <summary>How a mod's title is used to classify it as an NPC. Decided at scan time.</summary>
public enum NpcNameMatchMode
{
    /// <summary>The title match runs before any content evidence and beats it (the behavior before this setting).</summary>
    First = 0,

    /// <summary>
    /// Content decides first. The title only applies where content found nothing or only Skin, and it refines the
    /// sub-category of a structural NPC result. The default.
    /// </summary>
    AfterContent = 1,

    /// <summary>The title is never used.</summary>
    Off = 2,
}
```

- [ ] **Step 5: Split `Classify`**

In `ModTypeClassifier.cs` replace the head of `Classify` (the signature, the Rule -1 block and the `var keys = ...` line, lines 287-297) with:

```csharp
    public static ClassificationResult Classify(
        string modName, IEnumerable<string> changedItemKeys, NpcNameMatcher npcNameMatcher,
        NpcNameMatchMode nameMatch = NpcNameMatchMode.AfterContent)
    {
        // First: a known NPC/enemy/boss title outranks every structural rule below, including Rule 0's own
        // "always wins no matter what" (the original, user-confirmed trade-off). Kept as a mode because it still
        // helps single-named-NPC face/skin mods that have no structural signal.
        if (nameMatch == NpcNameMatchMode.First && npcNameMatcher.Match(modName) is { } nameMatch1)
            return new(ModCategory.NPC, SubCategoryFor(nameMatch1.Kind), ClassificationSource.NameHeuristic);

        var result = ClassifyStructural(changedItemKeys.Select(ChangedItemKeyParser.Parse).ToList());
        if (nameMatch != NpcNameMatchMode.AfterContent)
            return result;

        // A structural NPC (NPC-suffix key or "(Child)" key): the category stands, the title only names the kind.
        if (result.Category == ModCategory.NPC && result.Source == ClassificationSource.Structural)
            return npcNameMatcher.Match(modName) is { } refine
                ? result with { SubCategory = SubCategoryFor(refine.Kind) }
                : result;

        // Skin is the weakest customization evidence (almost every mod ships skin textures), and Unknown is no
        // evidence at all: a matching title decides these two, otherwise they stay as they were.
        if (result.Category == ModCategory.Skin || result == ClassificationResult.Unknown)
            return npcNameMatcher.Match(modName) is { } hit
                ? new(ModCategory.NPC, SubCategoryFor(hit.Kind), ClassificationSource.NameHeuristic)
                : result;

        return result;
    }

    // Everything Classify did before the name setting, after its name rule: placeholders, Gear, Mount, Minion,
    // structural NPC, Child, Animation/VFX, Furniture, Sound, then customization. Pure on the parsed keys.
    private static ClassificationResult ClassifyStructural(IReadOnlyList<ChangedItemKey> keys)
    {
```

Then delete the old `var keys = changedItemKeys.Select(ChangedItemKeyParser.Parse).ToList();` line if it remains, and leave the rest of the body (Rule 0 onward, ending with `return ClassificationResult.Unknown;`) as is. `keys.Any(...)` and `foreach (var key in keys)` work on `IReadOnlyList<ChangedItemKey>`.

- [ ] **Step 6: Run to verify pass**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ModTypeClassifierTests"`
Expected: PASS (all, including the four pinned `First` tests).

- [ ] **Step 7: Commit**

```bash
git add PenumbraOrganizer.Plugin/Organizer/Classification PenumbraOrganizer.Plugin.Tests/Organizer/Classification/ModTypeClassifierTests.cs
git commit -m "feat: NpcNameMatchMode in ModTypeClassifier (content wins by default)

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Carry the mode through the scan

**Files:**
- Modify: `PenumbraOrganizer.Plugin/LibraryWork/Pure/ScanProcessor.cs:48-60,87-88,122`
- Modify: `PenumbraOrganizer.Plugin/LibraryWork/ScanJob.cs:19-39,63-65,76-78`
- Modify: `PenumbraOrganizer.Plugin/Organizer/OrganizerState.cs:179-192,230`
- Modify: `PenumbraOrganizer.Plugin/Plugin.cs:540-546`
- Modify: `PenumbraOrganizer.Plugin/Configuration.cs` (new property, see Task 3; here only the use)
- Test: `PenumbraOrganizer.Plugin.Tests/LibraryWork/ScanProcessorTests.cs`, `PenumbraOrganizer.Plugin.Tests/Organizer/OrganizerStateTests.cs`

**Interfaces:**
- Consumes: `NpcNameMatchMode`, `ModTypeClassifier.Classify(..., NpcNameMatchMode)`.
- Produces: `ScanProcessor` ctor gains a last optional parameter `NpcNameMatchMode npcNameMatch = NpcNameMatchMode.AfterContent`; property `public NpcNameMatchMode NpcNameMatch { get; }`.
- Produces: `ScanJob` ctor gains optional `NpcNameMatchMode npcNameMatch = NpcNameMatchMode.AfterContent` (after `itemJobLookup`).
- Produces: `OrganizerState.NpcNameMatchByScan` (`NpcNameMatchMode?`, null = rows not from a scan that said) and `ReplaceScanAtomically(..., bool? weaponsClassified = null, NpcNameMatchMode? npcNameMatch = null)`.

- [ ] **Step 1: Write the failing scan-level tests**

Append to `ScanProcessorTests` (the class already has `NewProcessor` and `Seed`; extend `NewProcessor` first):

```csharp
    private static ScanProcessor NewProcessor(NpcNameMatchMode mode)
    {
        var processor = new ScanProcessor(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()),
            useScrapedNpcNameList: false,
            npcNameMatch: mode);
        processor.Prepare(CancellationToken.None);
        return processor;
    }

    [Fact] // "Zenos" is in the bundled NPC list. Gear key + matching title: the mode decides.
    public void NpcNameMatch_GearKeyWithMatchingTitle_FollowsTheMode()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        var first = NewProcessor(NpcNameMatchMode.First)
            .Process(Seed(missing, name: "Zenos Glam", changedItemKeys: "Ala Mhigan Gown"), CancellationToken.None);
        var after = NewProcessor(NpcNameMatchMode.AfterContent)
            .Process(Seed(missing, name: "Zenos Glam", changedItemKeys: "Ala Mhigan Gown"), CancellationToken.None);

        Assert.Equal(ModCategory.NPC, first!.Category);
        Assert.Equal(ModCategory.Gear, after!.Category);
    }

    [Fact]
    public void NpcNameMatch_KeylessMatchingTitleUnderOff_IsUnknown()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        var off = NewProcessor(NpcNameMatchMode.Off).Process(Seed(missing, name: "Zenos Redesign"), CancellationToken.None);

        Assert.NotEqual(ModCategory.NPC, off!.Category);
    }

    [Fact]
    public void NpcNameMatch_IsPublishedWithTheProcessor()
    {
        Assert.Equal(NpcNameMatchMode.Off, NewProcessor(NpcNameMatchMode.Off).NpcNameMatch);
    }
```

Add `using PenumbraOrganizer.Plugin.Organizer.Classification;` at the top of that file if absent. (The `Off` keyless row's `Category` is null/Unknown; `Assert.NotEqual(ModCategory.NPC, ...)` compares the nullable `ModCategory?` — if the compiler complains, use `Assert.False(off!.Category == ModCategory.NPC)`.)

Append to `OrganizerStateTests` (use the file's existing helper for building rows; if it has none, construct `new OrganizerModRow { Identifier = "a", Name = "A", Author = "x", CurrentPath = "A", ProposedPath = "A" }`):

```csharp
    [Fact]
    public void ReplaceScanAtomically_RecordsTheNpcNameMatchModeOfTheScan()
    {
        var state = new OrganizerState();
        var row = new OrganizerModRow { Identifier = "a", Name = "A", Author = "x", CurrentPath = "A", ProposedPath = "A" };

        state.ReplaceScanAtomically([row], new HashSet<string>(), npcNameMatch: NpcNameMatchMode.First);

        Assert.Equal(NpcNameMatchMode.First, state.NpcNameMatchByScan);
    }

    [Fact]
    public void ReplaceScanAtomically_WithoutAMode_RecordsNone()
    {
        var state = new OrganizerState();

        state.ReplaceScanAtomically([], new HashSet<string>());

        Assert.Null(state.NpcNameMatchByScan);
    }
```

Add `using PenumbraOrganizer.Plugin.Organizer.Classification;` if absent.

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ScanProcessorTests|FullyQualifiedName~OrganizerStateTests"`
Expected: build FAIL (`npcNameMatch` parameter / `NpcNameMatchByScan` missing).

- [ ] **Step 3: Implement**

`ScanProcessor.cs`: add the constructor parameter and property, and pass the mode to `Classify`.

```csharp
    public ScanProcessor(
        string configDirectory,
        bool useScrapedNpcNameList,
        IReadOnlySet<string>? knownHeliosphereIdentifiers = null,
        bool classifyWeapons = false,
        IItemJobLookup? itemJobLookup = null,
        NpcNameMatchMode npcNameMatch = NpcNameMatchMode.AfterContent)
    {
        _configDirectory = configDirectory;
        _useScrapedNpcNameList = useScrapedNpcNameList;
        _knownHeliosphereIdentifiers = knownHeliosphereIdentifiers ?? new HashSet<string>(StringComparer.Ordinal);
        ClassifiesWeapons = classifyWeapons;
        _itemJobLookup = itemJobLookup;
        NpcNameMatch = npcNameMatch;
    }
```

Below `ClassifiesWeapons`:

```csharp
    /// <summary>How this scan used each mod's title. Published with the rows.</summary>
    public NpcNameMatchMode NpcNameMatch { get; }
```

In `Process`, replace the `Classify` call:

```csharp
        var classification = ModTypeClassifier.Classify(item.Name, item.ChangedItemKeys, _npcNameMatcher, NpcNameMatch);
```

`ScanJob.cs`: add a field `private readonly NpcNameMatchMode _npcNameMatch;`, a constructor parameter `NpcNameMatchMode npcNameMatch = NpcNameMatchMode.AfterContent` after `itemJobLookup` (assign `_npcNameMatch = npcNameMatch;`), pass it on:

```csharp
        _processor = new ScanProcessor(
            _configDirectory, _useScrapedNpcNameList, _knownHeliosphereIdentifiers, _classifyWeapons,
            _classifyWeapons ? _itemJobLookup : null, _npcNameMatch);
```

and in `Publish`:

```csharp
            _processor?.BodyLabels, _processor?.ClassifiesWeapons, _processor?.NpcNameMatch);
```

Add `using PenumbraOrganizer.Plugin.Organizer.Classification;` to both files if absent.

`OrganizerState.cs`: below `WeaponsClassifiedByScan`:

```csharp
    /// <summary>
    /// The NPC name mode of the scan that produced the current rows. Null when the rows did not come from a scan
    /// that said (a test, an older caller). The Sort tab compares it with the setting to say "Scan again".
    /// </summary>
    public NpcNameMatchMode? NpcNameMatchByScan { get; private set; }
```

`ReplaceScanAtomically` gets a last parameter `NpcNameMatchMode? npcNameMatch = null`, and in the COMMIT block, next to `WeaponsClassifiedByScan = weaponsClassified;`:

```csharp
        NpcNameMatchByScan = npcNameMatch;
```

Add `using PenumbraOrganizer.Plugin.Organizer.Classification;` if absent.

`Plugin.cs` `RunScan`: add after `itemJobLookup: ItemJobLookup`:

```csharp
            itemJobLookup: ItemJobLookup,
            // The NPC title mode, read here on the framework thread and published with the rows.
            npcNameMatch: Config.NpcNameMatch));
```

(Remove the closing `));` from the old `itemJobLookup: ItemJobLookup));` line.) `Config.NpcNameMatch` is added in Task 3; to keep this task building, add that property now (see Task 3 Step 3, the property only).

- [ ] **Step 4: Run to verify pass**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ScanProcessorTests|FullyQualifiedName~OrganizerStateTests|FullyQualifiedName~LibraryWorkPurityTests"`
Expected: PASS (the purity test confirms `ScanProcessor` still references no Dalamud types).

- [ ] **Step 5: Commit**

```bash
git add PenumbraOrganizer.Plugin PenumbraOrganizer.Plugin.Tests
git commit -m "feat: scan carries the NPC name mode and publishes it with the rows

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 3: Persist the setting (fresh, upgrade, round-trip)

**Files:**
- Modify: `PenumbraOrganizer.Plugin/Configuration.cs` (property near `GearMultiBody`; `CreateFresh` line ~221)
- Test: `PenumbraOrganizer.Plugin.Tests/ConfigurationTests.cs`

**Interfaces:**
- Produces: `Configuration.NpcNameMatch` (`NpcNameMatchMode`, initializer `AfterContent`).

- [ ] **Step 1: Write the failing tests**

Check how `ConfigurationTests.cs` serializes (it round-trips with Newtonsoft; copy the helper it already uses for "save and reload", for example a `RoundTrip(Configuration)` method). Add:

```csharp
    [Fact]
    public void NpcNameMatch_FreshInstallDefaultsToAfterContent()
    {
        Assert.Equal(NpcNameMatchMode.AfterContent, Configuration.CreateFresh().NpcNameMatch);
    }

    [Fact] // An older saved config has no such property: the initializer supplies the default.
    public void NpcNameMatch_ConfigWithoutThePropertyLoadsAsAfterContent()
    {
        var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>("{\"Version\":3}")!;

        Assert.Equal(NpcNameMatchMode.AfterContent, loaded.NpcNameMatch);
    }

    [Theory]
    [InlineData(NpcNameMatchMode.First)]
    [InlineData(NpcNameMatchMode.Off)]
    [InlineData(NpcNameMatchMode.AfterContent)]
    public void NpcNameMatch_SurvivesSaveAndReload(NpcNameMatchMode mode)
    {
        var saved = new Configuration { NpcNameMatch = mode };

        var json = Newtonsoft.Json.JsonConvert.SerializeObject(saved);
        var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>(json)!;

        Assert.Equal(mode, loaded.NpcNameMatch);
    }
```

If `Configuration` has a required `Version` JSON shape different from `{"Version":3}`, use `"{}"`. Add `using PenumbraOrganizer.Plugin.Organizer.Classification;` if absent.

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ConfigurationTests"`
Expected: build FAIL (`NpcNameMatch` missing) — unless Task 2 already added the property; then the tests PASS immediately, which is fine (the property from Task 2 is the implementation).

- [ ] **Step 3: Implement the property**

In `Configuration.cs`, next to `GearMultiBody` (the line after `BodyPriority`):

```csharp
    /// <summary>
    /// How a mod's title is used to classify it as an NPC. Read when a scan starts and published with the rows, so a
    /// change needs a rescan. The initializer is the default for a fresh install AND for an older saved config that
    /// lacks the property; the plain default is <see cref="PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent"/>.
    /// </summary>
    public PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode NpcNameMatch { get; set; }
        = PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent;
```

`CreateFresh()` builds `new Configuration { ... }`, which already takes the initializer; no change needed there (the test pins it).

- [ ] **Step 4: Run to verify pass**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~ConfigurationTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add PenumbraOrganizer.Plugin/Configuration.cs PenumbraOrganizer.Plugin.Tests/ConfigurationTests.cs
git commit -m "feat: Configuration.NpcNameMatch, default AfterContent for fresh and older configs

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 4: The rescan hint and the Sort tab controls

**Files:**
- Modify: `PenumbraOrganizer.Plugin/Windows/CategoryLayoutEditor.cs:39-47` (add the note helper)
- Modify: `PenumbraOrganizer.Plugin/Windows/SortPanel.Advanced.cs:274` (NPC panel)
- Modify: `PenumbraOrganizer.Plugin/Windows/SortPanel.Recommended.cs` (`DrawRecommended`)
- Modify: `PenumbraOrganizer.Plugin/Windows/HelpTopics.cs`, `PenumbraOrganizer.Plugin/Resources/help-content.json`
- Test: `PenumbraOrganizer.Plugin.Tests/Windows/CategoryLayoutEditorTests.cs` (create if it does not exist; otherwise append), `PenumbraOrganizer.Plugin.Tests/LibraryWork/ScanJobPublishTests.cs` is NOT needed (the scan test below uses `OrganizerState` directly).

**Interfaces:**
- Consumes: `OrganizerState.NpcNameMatchByScan`, `Configuration.NpcNameMatch`.
- Produces: `CategoryLayoutEditor.NpcNameRescanNote(NpcNameMatchMode selected, bool hasRows, NpcNameMatchMode? scannedWith)` returning `string?`, and `const string NpcNameRescanHint`.

- [ ] **Step 1: Write the failing hint tests**

```csharp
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

    [Fact] // The scan builds the replacement first: a scan that throws before the commit keeps rows AND mode together.
    public void AScanThatFailsBeforeTheCommit_KeepsThePreviousRowsAndMode()
    {
        var state = new OrganizerState();
        state.ReplaceScanAtomically([Row("a")], new HashSet<string>(), npcNameMatch: NpcNameMatchMode.First);
        var bad = new OrganizerModRow[] { Row("dup"), null! };

        Assert.ThrowsAny<Exception>(() =>
            state.ReplaceScanAtomically(bad, new HashSet<string>(), npcNameMatch: NpcNameMatchMode.Off));

        Assert.Equal(NpcNameMatchMode.First, state.NpcNameMatchByScan);
        Assert.Contains(state.Mods, m => m.Identifier == "a");
    }
}
```

And a processor-level check that the rows a real rescan publishes are Gear for a matching-title Gear mod. Append to `ScanProcessorTests`:

```csharp
    [Fact] // Start under First, switch to AfterContent, rescan: the published row, the recorded mode and the hint agree.
    public void ARescanUnderAfterContent_PublishesGearAndTheNewMode()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var state = new OrganizerState();

        var firstRow = NewProcessor(NpcNameMatchMode.First)
            .Process(Seed(missing, name: "Zenos Glam", changedItemKeys: "Ala Mhigan Gown"), CancellationToken.None)!;
        state.ReplaceScanAtomically([firstRow], new HashSet<string>(), npcNameMatch: NpcNameMatchMode.First);
        Assert.Equal(ModCategory.NPC, state.Mods.Single().Category);

        var processor = NewProcessor(NpcNameMatchMode.AfterContent);
        var secondRow = processor.Process(
            Seed(missing, name: "Zenos Glam", changedItemKeys: "Ala Mhigan Gown"), CancellationToken.None)!;
        state.ReplaceScanAtomically([secondRow], new HashSet<string>(), npcNameMatch: processor.NpcNameMatch);

        Assert.Equal(ModCategory.Gear, state.Mods.Single().Category);
        Assert.Equal(NpcNameMatchMode.AfterContent, state.NpcNameMatchByScan);
        Assert.Null(PenumbraOrganizer.Plugin.Windows.CategoryLayoutEditor.NpcNameRescanNote(
            NpcNameMatchMode.AfterContent, state.HasScanned, state.NpcNameMatchByScan));
    }
```

(If `ReplaceScanAtomically` does not throw on a null row in your build, `AScanThatFailsBeforeTheCommit...` must use another pre-commit failure: build the failing input with two rows whose `CurrentPath` is `null`, because `GetVirtualParent` is called before the commit. If neither throws, delete that one test and keep the rest; the build-then-swap is the existing, separately tested guarantee.)

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~NpcNameRescanNoteTests|FullyQualifiedName~ARescanUnderAfterContent"`
Expected: build FAIL (`NpcNameRescanNote` missing).

- [ ] **Step 3: Implement the note**

In `CategoryLayoutEditor.cs`, below `WeaponRescanNote`:

```csharp
    /// <summary>Shown under the NPC name setting when the current rows were scanned with another mode.</summary>
    public const string NpcNameRescanHint = "Scan again so mods are classified with this NPC name setting.";

    /// <summary>
    /// The NPC name rescan hint, or null. The mode decides at SCAN time how a title is used and rows keep no key
    /// evidence, so the rows only match the setting after a scan made with it. Compares the full mode, not a flag,
    /// so First to AfterContent (the change that moves a gear mod out of NPC) is caught. Rows from no known scan
    /// show nothing: there is nothing to compare.
    /// </summary>
    public static string? NpcNameRescanNote(
        PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode selected, bool hasRows,
        PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode? scannedWith) =>
        hasRows && scannedWith is { } scanned && scanned != selected ? NpcNameRescanHint : null;
```

- [ ] **Step 4: Run to verify pass**

Run: `dotnet test --nologo -v q --filter "FullyQualifiedName~NpcNameRescanNoteTests|FullyQualifiedName~ARescanUnderAfterContent"`
Expected: PASS.

- [ ] **Step 5: The Advanced control (NPC category panel)**

In `SortPanel.Advanced.cs`, inside `DrawCategoryPanels`, add before the `if (category == ModCategory.NPC && states.ScrapedNpcCheckbox.Visible)` block (line ~274):

```csharp
        if (category == ModCategory.NPC)
            DrawNpcNameMatch(state, config, saveConfig);
```

and add the method to the same partial class (after `DrawCategoryPanels`), with the choices array in the style of `MultiBodyChoices`:

```csharp
    private static readonly (PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode Mode, string Label)[]
        NpcNameChoices =
    [
        (PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent, "After the mod's files (recommended)"),
        (PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.First, "Before the mod's files"),
        (PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.Off, "Never by name"),
    ];

    private void DrawNpcNameMatch(OrganizerState state, Configuration config, Action saveConfig)
    {
        ImGui.Spacing();
        FieldLabel.Draw("NPC name match");
        ImGui.SetNextItemWidth(260);
        var current = config.NpcNameMatch;
        if (ImGui.BeginCombo("##npc-name-match", NpcNameChoices.First(c => c.Mode == current).Label))
        {
            foreach (var (mode, label) in NpcNameChoices)
            {
                if (ImGui.Selectable($"{label}##npc-name-{mode}", mode == current) && mode != current)
                {
                    config.NpcNameMatch = mode;
                    saveConfig();
                }
            }
            ImGui.EndCombo();
        }
        Help.Tooltip(HelpTopics.SortNpcNameMatch);
        ImGui.TextDisabled("A mod's files decide first; the title only helps skin-only, unclear or key-less mods.");

        if (CategoryLayoutEditor.NpcNameRescanNote(config.NpcNameMatch, state.HasScanned, state.NpcNameMatchByScan) is { } rescan)
            ImGui.TextDisabled(rescan);
    }
```

In `HelpTopics.cs` add `public static readonly HelpTopic SortNpcNameMatch = new("sort.npc-name-match");` next to the other Sort topics, and add to `Resources/help-content.json` (copy the entry shape of an existing `sort.*` topic with a `"short"` field such as `HelpTopics.SortResetLayout`'s entry):

```json
    {
      "id": "sort.npc-name-match",
      "short": "Decides how a mod's title is used to file it as an NPC. After the mod's files (recommended): Face, Hair, Body, Gear and similar files win, and the title only helps mods with skin-only or no clear files. Before: the title wins over everything. Never: titles are ignored. Applies at the next scan."
    },
```

(`HelpTopicUsage`/a test checks that every topic id used in code exists in the JSON and vice versa; run the Help tests in Step 8.)

- [ ] **Step 6: The Recommended line**

At the end of `DrawRecommended` in `SortPanel.Recommended.cs` (outside the `customised > 0` block), add:

```csharp
        if (config.NpcNameMatch != PenumbraOrganizer.Plugin.Organizer.Classification.NpcNameMatchMode.AfterContent)
        {
            ImGui.Spacing();
            ImGui.TextDisabled(
                "NPC name match is changed in Advanced; Recommended is \"After the mod's files\".");
        }
```

- [ ] **Step 7: Build**

Run: `dotnet build -c Debug --nologo -v q`
Expected: `Build succeeded.`

- [ ] **Step 8: Run the whole test suite**

Run: `dotnet test --nologo -v q`
Expected: all pass (3035 plus the new tests); the Help tests confirm `sort.npc-name-match` exists in both places.

- [ ] **Step 9: Commit**

```bash
git add PenumbraOrganizer.Plugin PenumbraOrganizer.Plugin.Tests
git commit -m "feat: NPC name match setting on the Sort tab with a rescan hint

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 5: Documentation and release-note text

**Files:**
- Modify: `docs/USER_GUIDE.md` (the Sort / NPC category section; the guide is rebuilt to PDF later, do NOT rebuild the PDF here)
- Create: `docs/RELEASE_NOTES_NEXT.md` (only if no unreleased notes file exists; otherwise append to it)

- [ ] **Step 1: Guide section**

In `docs/USER_GUIDE.md`, in the Advanced Sort section where categories and their settings are described, add:

```markdown
#### NPC name match

A mod is filed as an NPC when its files say so (NPC keys, child models), or when its title matches a known NPC, enemy or boss name. **NPC name match** (Advanced, NPC category) decides which wins:

- **After the mod's files (recommended).** Face, Hair, Body, Gear and similar files decide first. The title only decides mods whose files show nothing or only skin textures, and it names the kind (NPCs, Enemies, Bosses) of mods that are already NPCs by their files.
- **Before the mod's files.** The title always wins (how earlier versions worked).
- **Never by name.** Titles are ignored.

The setting is used when you scan, so scan again after changing it. A gear mod with a title like a boss name, for example, is now filed as Gear instead of NPCs.
```

- [ ] **Step 2: Release-note text**

Create (or append to) the unreleased notes with the following entries. Check `docs/` for a file named like `RELEASE_NOTES_0.7.2.0.md` first; if one exists, append there instead.

```markdown
## Fixes
- A gear, face, hair or body mod whose title matches an NPC, enemy or boss name is no longer filed as an NPC. The mod's files decide first; the title only helps skin-only or unclear mods.
- A root-only sort no longer switches off the workbook's "As suggested by Sort" export. The Sort tab now says when that export is off and how to turn it back on.

## Upgrade note
After updating, your next scan may classify previously name-matched mods as Gear, Face, Hair, or Body. To keep the previous behavior, choose **Before the mod's files** under NPC name match (Sort > Advanced > NPC) before scanning.
```

- [ ] **Step 3: Final verification and commit**

Run: `dotnet test --nologo -v q` then `dotnet build -c Debug --nologo -v q`
Expected: all tests pass; `Build succeeded.`

```bash
git add docs
git commit -m "docs: guide section and release-note text for the NPC name match setting

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

## Self-review (against the spec)

- **AfterContent order** (spec "AfterContent order"): Task 1 covers step 1 (structural NPC refine), step 2 (return unchanged: Gear/Face/Hair/Body/placeholder tests), step 3 (Skin/Unknown title try with the original result returned on a miss, including Icon, `Customization: Unknown`, Skin + Icon, keyless).
- **Structural NPC rows table:** the `AfterContent_StructuralNpc_*` tests (both routes, hit and miss), `First_NameBeatsGear` and the pinned `First` structural-suffix test, `Off_StructuralNpcWithBossTitle_*` (all three fields), `AfterContent_GearPlusNpcSuffix_StaysGear`.
- **Plumbing:** the mode flows through `ScanProcessor` (Task 2, with the scan-level `First` vs `AfterContent` and `Off` tests), the persistence tests (Task 3: fresh, older config, round-trip), the rescan hint with full-mode comparison, successful rescan, switch-back and failed scan (Task 4), the UI on Advanced + the Recommended line, Help topic, guide and release-note sentence (Tasks 4-5).
- **Not in this plan (per spec):** the reorderable priority list, the static NPC list audit, the PDF.
- **Known unknowns for the implementer:** the exact `ConfigurationTests` round-trip helper, whether `ReplaceScanAtomically` throws on a null row (a fallback is given), and the JSON shape of a `sort.*` help entry; each is flagged in its step.
