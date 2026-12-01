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

1. Placeholders, Gear, Mount, Minion, structural NPC, Child, Animation/VFX, Furniture, Sound (unchanged).
2. Customization: Face > Hair > Body (unchanged).
3. NPC name match, applied to: Skin-only customization, `Customization: Unknown`, keyless mods, Icon-only mods.
4. Unknown.

Decision (user, 2026-12-01): a name match beats Skin-only evidence, because skin textures are a side effect of nearly every customization mod and NPC skin mods must keep filing as NPC.

### Structural NPC rows

A structural NPC key keeps its category. The name match is still consulted to refine the sub-category (NPCs / Enemies / Bosses), never to change the category.

## Plumbing

- The mode reaches `Classify` through the path the NPC matcher already uses. Default `AfterContent`; a missing value in an old config reads as the default.
- Classification happens at scan time and rows keep no key evidence, so changing the setting needs a rescan. Reuse the Weapon split's rescan note (`CategoryLayoutEditor.WeaponRescanNote`, `WeaponsClassifiedByScan` precedent).
- UI: shown on the Sort tab Advanced screen with the other classification settings; the Recommended screen shows the default without a control. Help topic and USER_GUIDE section added.
- The sort fingerprint does not include classification; a rescan already clears it. No change.

## Tests

- Update the four name-first tests in `ModTypeClassifierTests` (`Classify_NameMatchOverridesCustomizationFace`, `...Gear`, `...SmallclothesPlaceholder`, `...StructuralNpcSuffix`) to pin `First`.
- Add AfterContent cases: Rose Garden with a Gear key files as Gear; Face, Hair and Body keys beat the name; a Skin-only mod with a matching title files as NPC; a keyless mod with a matching title files as NPC; a structural NPC keeps its category and takes its sub-category from the name; `Off` ignores names in every case.
- Existing tests that already pass stay as they are: `Classify_EmptyChangedItemsStillChecksName`, `Classify_NoNameMatch_StructuralClassificationUnaffected`, `ScanProcessorTests.NpcNameHeuristic_IsApplied`, `NonGearMod_ReportsNotApplicable`.
- Library search is unaffected: it uses `ClassifyKeyFacet` and its own `MatchedByNpcNameHeuristic` flag.

## Out of scope

- A reorderable category priority list (revisit only if conflicts beyond name versus content appear).
- Auditing the static NPC list for common-phrase entries such as "Rose Garden".
- The USER_GUIDE.pdf rebuild (last, needs new screenshots).
