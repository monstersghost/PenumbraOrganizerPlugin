# NPC name match order (design)

Date: 2026-12-01. Status: awaiting review. Scope: the setting only; a reorderable category priority list is deferred.

## Problem

`ModTypeClassifier.Classify` checks the NPC name match first (Rule -1, `ModTypeClassifier.cs` ~294). A mod whose title matches an NPC name is filed as NPC even when its files plainly say Gear, Face, Hair or Body. Example: `[Prise] Rose Garden` (gear) went to NPCs because "Rose Garden" is in the Bosses static list. Content evidence should win; the name should be a late fallback.

## Setting

`NpcNameMatch`, stored in `Configuration.NpcNameMatch`, built on the `MultiBodyGear` pattern:

| Value | Behavior |
|---|---|
| `First` | Today's behavior: the name beats everything. |
| `AfterContent` (new default) | Content decides first; the name applies only where content found nothing, or only Skin. |
| `Off` | Names never classify. |

### AfterContent order

Run the structural classifier exactly as today, without the name rule first. Then:

1. If the structural pass was won by a structural NPC rule (the NPC-suffix key or the `(Child)` key), try the title once and, on a hit, keep category NPC and source `Structural` but fill the sub-category (NPCs / Enemies / Bosses). On a miss the result stays `(NPC, null, Structural)`. Nothing else about it changes.
2. If the structural result is anything else other than `Skin` or `ClassificationResult.Unknown`, return it unchanged. This covers placeholders, Gear, Mount, Minion, Animation/VFX, Furniture, Sound, Face, Hair and Body, and all precedence among them stays as it is. Gear plus an NPC-suffix key therefore returns Gear, because Gear already won the structural pass.
3. If the result is `Skin` or `Unknown`, try the title once. On a hit return NPC with the matched sub-category (NPCs / Enemies / Bosses) and source `NameHeuristic`. On a miss return the original result (`Skin` stays `Skin`, `Unknown` stays `Unknown`).

This defines the mixed cases without a new `ModCategory`: Skin + Icon, Icon-only, `Customization: Unknown`, keyless mods, and Skin + Face (Face wins, name not consulted).

Decision (user, 2026-12-01): a name match beats Skin-only evidence, because skin textures are a side effect of nearly every customization mod and NPC skin mods must keep filing as NPC.

### Structural NPC rows

Two rules produce a structural NPC: an NPC-suffix key and a `(Child)` customization key. Both give category NPC, sub-category null, source `Structural` today.

| Mode | Structural NPC (either route), title hit | Title miss |
|---|---|---|
| `First` | NPC, sub-category from the name, source `NameHeuristic` (the name rule runs first, as today) | NPC, null, `Structural` |
| `AfterContent` | NPC, sub-category from the name, source stays `Structural` | NPC, null, `Structural` |
| `Off` | NPC, null, `Structural` | NPC, null, `Structural` |

A Gear key plus an NPC-suffix key stays Gear under `AfterContent` (Gear wins before the structural NPC rule). Tests assert category, sub-category and source, never category alone.

## Plumbing

- The mode reaches `Classify` through the path the NPC matcher already uses, and `ScanProcessor` passes it through (a processor that ignored it would always behave as `First` or the default).
- Persistence: `Configuration.NpcNameMatch` has the initializer `AfterContent`, and `CreateFresh()` sets it too. An existing saved config without the property deserializes to the initializer; both paths must yield `AfterContent`, and explicit `First` and `Off` survive save and reload.
- Rescan hint: classification happens at scan time and rows keep no key evidence. The Weapon split's hint compares booleans, which cannot show a `First` to `AfterContent` change. Capture the full mode at scan start, publish it with the rows on successful completion (alongside the weapon flag in `ReplaceScanAtomically`), and compare it with the selected mode. Switching back before rescanning clears the hint; a cancelled scan leaves the previous rows and their mode together.
- UI: on the Sort tab Advanced screen with the other classification settings. On Recommended, when an Advanced override is active, label `AfterContent` as the recommended value. Help topic and USER_GUIDE section added.
- The sort fingerprint does not include classification; a rescan already clears it. No change.
- Release notes carry one upgrade sentence: "After updating, your next scan may classify previously name-matched mods as Gear, Face, Hair, or Body. To keep the previous behavior, choose First in Sort > Advanced before scanning."

## Tests

- Update the four name-first tests in `ModTypeClassifierTests` (`Classify_NameMatchOverridesCustomizationFace`, `...Gear`, `...SmallclothesPlaceholder`, `...StructuralNpcSuffix`) to pin `First`.
- Classifier cases under `AfterContent` (matching title unless noted): Gear key files as Gear (Rose Garden); Face, Hair, Body keys beat the name; Smallclothes placeholder stays Body; Skin + Face files as Face; Skin-only hit files as NPC with `NameHeuristic`; Skin-only miss stays Skin (`Classify_CustomizationSkinOnly_IsSkin`); Icon-only hit files as NPC; `Customization: Unknown` hit files as NPC; keyless hit files as NPC; NPC-suffix and `(Child)` routes each refine the sub-category with source `Structural`; Gear + NPC-suffix stays Gear.
- `Off`, with a known boss title: an NPC-suffix key and a `(Child)` key each give exactly `(NPC, null, Structural)` (a `"Bosses"` sub-category would be a bug); Skin-only gives exactly `(Skin, null, Structural)`; the keyless case gives `ClassificationResult.Unknown`. Assert all three fields each time.
- Scan level (public `ScanProcessor`): a matching title with a Gear key gives NPC under `First` and Gear under `AfterContent`; a matching keyless title gives Unknown under `Off`. Keep `Classify_EmptyChangedItemsStillChecksName` and `ScanProcessorTests.NpcNameHeuristic_IsApplied`.
- Config: fresh install and old-config load both give `AfterContent`; `First` and `Off` round-trip.
- Hint: switching the mode shows it, switching back clears it, a cancelled scan keeps rows and mode together. A successful rescan clears it: start with rows scanned under `First`, select `AfterContent`, rescan a matching-title Gear mod, and assert together that the published row is Gear, the recorded scan mode is `AfterContent`, and the hint is gone.
- Library search is unaffected: it uses `ClassifyKeyFacet` and its own `MatchedByNpcNameHeuristic` flag.

## Out of scope

- A reorderable category priority list (revisit only if conflicts beyond name versus content appear).
- Auditing the static NPC list for common-phrase entries such as "Rose Garden".
- The USER_GUIDE.pdf rebuild (last, needs new screenshots).
