# User Guide

How to use the Penumbra Organizer plugin, tab by tab. For what the plugin is and why it exists, see the main [README.md](../README.md). For how mods are classified and sorted, see [HOW_SORTING_WORKS.md](HOW_SORTING_WORKS.md).

## Getting the plugin

Install it through the plugin repository described in [README.md](../README.md#installing). It updates itself. To build from source or load a dev build, see [DEVELOPMENT.md](DEVELOPMENT.md).

## Requirements

Dalamud (through XIVLauncher) and Penumbra, installed and enabled. Every tab needs Penumbra. If it isn't running, Refresh mod list shows a connection error instead of your mods.

## Title bar

Three icons sit in the title bar, left of Dalamud's own. Each opens a page in your browser:

- Code icon: the GitHub repository.
- Chat icon: the Discord server, for help.
- Mug icon: the Ko-fi page, if you want to support the project.

## About the pictures

All screenshots are from the game. Your numbers, mod names and folders will differ.

## The eight tabs

### Scan

![The Scan tab: Refresh mod list, the loaded library, Live events and Unused mods](images/scan.png)

Every session starts here. Nothing in the plugin updates by itself.

#### Refresh mod list

Reads every installed mod from Penumbra, then classifies each one (see [HOW_SORTING_WORKS.md](HOW_SORTING_WORKS.md)). Scan first, and scan again whenever mods are installed, removed or moved outside the plugin. A scan only reads. It never moves anything.

The scan runs in the background, so the game keeps responding. A progress line and a Cancel button replace the button while it works. Cancelling keeps your previous library as it was. While a scan runs, Apply, Restore, Create Backup, Folder Cleanup, the Sort controls and Import Workbook are disabled, each with a note saying why.

A scan stops early, on purpose, if your mod list changes while it runs. Its results would no longer match your library, so they are thrown away and you are asked to scan again. Your previous scan stays in place.

#### What the tab shows

A count of loaded mods, then the library: name, author and current path. Protected mods are drawn in the protected colour, so you can see what Sort will leave alone.

**Live events** lists the mods Penumbra reports as added, deleted or moved. It is only information. It does not scan for you.

#### Unused mods

The collapsed **Unused mods** section finds mods that no collection enables. Press **Check unused mods**. Tick **Only my active collection** first to check just that one. The list shows each unused mod with its path and size. Checking only reads.

Tick the mods you want to set aside (**Select all** and **Select none** help) and press **Move N selected to Unused**. They are staged under an `Unused` folder, keeping their folder structure, and nothing moves until you apply on Review Changes. Protected mods can't be ticked. Tick **Protect the Unused folder** to add a protect rule, so a later whole-library sort doesn't pull them back out.

### Protect

Protection stops the plugin proposing a move for a mod. A protected mod keeps its path through every Sort, and Apply skips it. Nothing on this tab moves anything.

![The Protect tab: the Heliosphere and Proteus mode dropdowns, the folder tree with tri-state boxes, and the mod list below it](images/protect-tree.png)

The search box at the top filters both lists by name, author, identifier or path.

#### Three sources of protection

A mod is protected if any of these is true:

1. Its own checkbox in the Mods list.
2. A folder rule on a folder above it. The note reads `(via folder: Gear)`.
3. A tool manages it, shown as `(Heliosphere)` or `(Proteus)`. The plugin leaves these alone by default. See [Heliosphere and Proteus mods](#heliosphere-and-proteus-mods).

They are independent. To free a mod, clear whichever source protects it. That is why the notes name the source.

#### The folder tree

**Folders** shows every folder your mods sit in, plus any folder that still has a rule but is now empty. Each row shows how many mods are protected out of how many it holds, and how many subfolders it has. The folders you open stay open. Drag the thin bar below the list to resize it.

Each row has one box. Clicking it cycles through three states:

| Box | Meaning |
| --- | --- |
| `[ ]` | No rule. The folder follows the nearest rule above it. |
| `[x]` | Protected. Nothing in this folder or below it moves. |
| `[-]` | Excluded. This folder and everything below it can be sorted, even if a parent is protected. |

The nearest rule wins. That lets you protect a folder except one subfolder, and nest further: protect `haloween`, exclude `haloween/animation`, protect `haloween/animation/keep`.

A dim box was inherited from a folder above (hover to see which). A solid box is this folder's own rule. Clicking a dim box first gives the folder its own rule, so going from an inherited `[x]` to `[-]` takes two clicks.

#### What an exclude does not free

An exclude only removes the folder's protection. Inside it, a mod you ticked yourself stays protected, and so does a tool-managed mod while its mode is Protected. Those are per-mod choices, and a folder rule shouldn't undo them silently.

To clear those too, use **Unprotect N inside** on the folder's row. It clears every mod under the folder, at any depth, whatever protected it, and asks first.

![The confirmation prompt shown by Unprotect N inside](images/protect-unprotect-confirm.png)

The number on the button is what it can actually free. With nothing to free, there is no button. Also:

- On an excluded folder, the button keeps the exclude and clears only per-mod protection. Removing the exclude would put everything straight back under the protected parent.
- It never overrides a protected parent. Escaping a parent takes a deliberate click on the box.
- For tool-managed mods, it lasts for the session. The next scan applies the tool's mode again.

#### Searching the tree

Typing in the search box narrows the tree to matching branches and opens them. Clearing the search restores the tree as it was. What a search opens is never saved.

![Searching for "animation" narrows the tree to matching branches and opens them](images/protect-search.png)

#### The Mods list

**Mods** lists every scanned mod with its own checkbox. A protected mod's proposed path always equals its current path. If anything does change one, Review Changes flags a "protected mod changed" error.

**Protect all** protects every mod. Once everything is protected, the button reads **Unprotect all** and clears every protection, including the ones you ticked. Unprotecting a mod by hand persists across scans, together with your folder rules.

#### Heliosphere and Proteus mods

[Heliosphere](https://heliosphere.app/) and [Proteus](https://github.com/solona-m/proteus) each manage some of your mods. When the scan finds mods from a tool, the tab shows a dropdown for it with the mod count:

- **Protected** (default): left where they are.
- **Sort inside their folder**: sorted like other mods, but kept under the top-level folder they already sit in (`Proteus Upscales/Gear/Top/...`). Mods at the very top, or already in one of the sorter's own folders such as `Gear`, sort normally.
- **Treat as normal**: sorted like everything else.

The choice is saved. A tool with no mods in your library shows no dropdown. Heliosphere mods are recognised by an `hs-` directory prefix, an `[HS] ` name prefix, a `heliosphere.json` file, or an earlier scan. Proteus mods are the ones whose `meta.json` author is exactly `Proteus`.

Proteus also keeps one mod called `Proteus`. Once it exists, **Place the Proteus managed mod at the root** files it at the top of the library instead of inside the Proteus folder.

A protection you set yourself (a ticked mod or a protected folder) still beats a tool's mode.

**New Heliosphere and Proteus mods.** Heliosphere puts a new mod at the top level. In Protected mode the new-mod popup has nothing to sort, so it shows a notice ("1 new Heliosphere mod added. Heliosphere mods are Protected, so it stays where it is.") with **Open Protect tab** and **OK**. In the other two modes, the new mods are offered like any other. See [Auto sort and the new-mod popup](#auto-sort-and-the-new-mod-popup). The Sort tab's bar also repeats both modes.

#### Sort inside folders

A collapsible list under the two mode dropdowns. Pick a folder at any depth, such as `.Character specific mods`, and press **Add**. Its mods are sorted again beneath it (`.Character specific mods/Gear/...`) using your Sort settings, with numbering kept per folder. A subfolder works too: write it as a path, like `.Character specific mods/Alice`. The deepest chosen folder that contains a mod wins, so choosing both `.Chars` and `.Chars/Alice` keeps Alice's mods under Alice.

Example: protect `.Character specific mods`, set one character's subfolder to `[-]`, and add that subfolder here. Only that character's mods are re-sorted. A chosen folder that is still protected is marked, because nothing inside it will move. Folders the sorter makes itself (such as Gear) can't be chosen. **Remove** sends the mods back to the normal folders on the next sort. The list is empty by default.

Templates keep mods in a chosen folder under it. The template preview doesn't show that prefix yet, and the workbook export ignores this setting.

#### Two things that catch people out

**Protected mods at the top level.** If protected mods sit at the very top of your library, the tab says so in yellow. Sorting can never file them away, because protection means no path is ever proposed. Heliosphere and Proteus install new mods there, and in Protected mode they are protected by the same scan that finds them, so this can happen on its own. Untick one and it sorts normally.

**Protect all, then free one folder.** Protect all ticks every mod and no folder, so there is no folder to untick and Sort reports "apply to 0 mods". Use Protect all, then **Unprotect N inside** on the folder you want sorted.

Protection only governs Sort and Apply. Restoring a snapshot from History reproduces its recorded paths whatever the current protection.

### Sort

![The Sort tab on Recommended: the pinned bar with the mode switch, Sort, the Heliosphere and Proteus status line and Open Protect tab; the Recommended layout card with Group by, What to sort, four example paths and "2 categories customised" with Show in Advanced and the coloured Reset all to Recommended button; What Recommended does; Auto sort; Manual assignment](images/sort-recommended.png)

Choose a layout and press Sort. That works out a proposed folder path for every unprotected mod and moves nothing. Only Apply, on Review Changes, changes your library.

The tab has two screens, **Recommended** and **Advanced**. Both sort the same library with the same saved settings. Advanced just shows more of them. The tab opens on Recommended unless a category is customised.

#### The pinned bar

The bar at the top stays in view while the rest scrolls. It holds:

- The **Recommended | Advanced** switch. It works even while a scan runs.
- **Sort**, the purple button. It is greyed while a scan or an Apply runs.
- A scope line after a Sort, such as "Will sort 1450 of 1723 mods: whole library." It also says how many mods rules filed, any rule skipped because of a mistake, and any mod a rule left in place because its folder couldn't be built (see [Sort rules](#sort-rules)).
- **?**, which opens the Help tab at its Sort section.

"Selection changed since the last sort." appears when you change a split, folder, creator folder, Group by, a race setting or a rule after sorting. Press Sort again. Sorting always starts from scratch, so pressing it repeatedly is safe.

One more line in the bar repeats the Protect tab's Heliosphere and Proteus modes, for example "22 Heliosphere mods: Protected (not sorted). Change this on the Protect tab." It has an **Open Protect tab** button. It is yellow when protected tool mods won't be sorted, and hidden when you have none. You change the modes only on the Protect tab.

Everything on this tab is remembered between sessions: Group by, every category's layout, the race settings, body priority, rules and the Auto sort choices. Only the proposals (reset by a rescan) and What to sort are not.

#### Group by and What to sort

Both screens start with these two controls.

**Group by** sets the shape of the path:

| Choice | Result |
| --- | --- |
| Creator | `{Creator}/{ModName}` |
| Mod type | `{Category}[/{SubCategory}]/{ModName}` |
| Type then creator | `{Category}[/{SubCategory}]/{Creator}/{ModName}` |
| Creator then type | `{Creator}/{Category}[/{SubCategory}]/{ModName}` |

`{Category}` is the category's folder from Advanced (`Gear`, or your own name such as `Equipment/Gear`). The split folders go where `[/{SubCategory}]` is. In Advanced, each category can move its creator folder or drop it, so one category can differ from this shape. A mod with no creator or category goes to `Review/{ModName}`, so it's easy to find. Under Group by Creator, every split and creator setting is greyed out, because grouping by creator never looks at a mod's type. Your settings come back when you switch Group by back.

**What to sort** is **Whole library** (every unprotected mod) or **Only loose mods in the root** (anything already in a folder stays). It isn't saved between sessions.

#### Recommended

One card: Group by, What to sort, and four live example paths (Gear, Hair, Body, NPC) with the type folders, creator and split folders in their own colours. They change as you change anything.

If you have customised a category, a yellow line says how many, with **Show in Advanced** and **Reset all to Recommended**. The examples then show your layout, so this screen never describes a layout Sort won't use. Rules are edited in Advanced only but still apply here. While any rule is active, a line says so ("2 rules active, edit them in Advanced") with **Show rules**.

**What Recommended does** lists the layout in one line per kind of mod:

- Gear by body type, then slot. Accessories stay out of body folders. Hands and feet share a folder.
- Hair by hair number, three digits.
- Body by body type, then part (`Body/10. Bibo+/00. Replacer`).
- NPC by kind: NPCs, Bosses, Enemies.
- Emotes by the emote they replace.
- Everything else in one folder per type.

**Customise per category** opens Advanced.

#### Advanced

![Advanced with Gear selected: the coloured Reset all to Recommended button, the Custom badge and Reset to Recommended beside Gear, the Gear folder, Creator folder set to After type folders, the Body type and Equipment slot splits numbered 1 and 2, Hands and feet in one shared folder, the example path, and the Body types card with the Gear for several bodies dropdown, First-choice body, Check my collection and the full priority order](images/sort-advanced-gear.png)

The header says "N of 16 categories customised" and has **Select all splits** and **Reset all to Recommended**, then Group by and What to sort.

The 16 kinds of mod are listed on the left: Gear, Weapon, Face, Hair, Body, Skin, NPC, Minion, Mount, Pet, Ornament, Furniture, VFX, Sound, Animation and Others. A **Custom** badge marks one that differs from Recommended. One without a badge follows Recommended, including later improvements. Pick a category and its settings appear on the right:

- **Folder** is the category's top folder. You can nest it with `/`, like `Equipment/Gear`. It must be relative, with no empty part, no `.` or `..`, and at most 260 characters. An invalid name shows a red message and isn't saved. A valid one saves when you leave the box. A yellow note warns when another category uses the same folder, or when the folder is inside a protected or sort-inside folder. Renaming moves nothing until you Sort and Apply.
- **Creator folder** is **None**, **Before type folders** or **After type folders**. "Follows Group by" shows while the category takes it from Group by.
- **Splits** are switches, and a split that's on shows its folder depth (1, 2, 3). The order is fixed. A split that can't apply right now is greyed, keeps its setting, and its tooltip says why. **Hands and feet in one shared folder** is a checkbox under Gear's Equipment slot, with no number because it adds no folder.
- **Example** is one live path with your settings.

| Category | Splits |
| --- | --- |
| Gear | Body type; Equipment slot (with Hands and feet in one shared folder) |
| Weapon | Job |
| Face | Race; Eyes by race |
| Hair | Race; Hair number |
| Body | Part and body type; Tails, ears and horns by race; Racial scaling by race |
| Skin | Race |
| NPC | Kind |
| Animation | Emote |

Some settings sit under the category they affect:

- **Hair:** Priority race and Midlander fallback, while Hair number is on.
- **Hair, Face, Skin and Body:** the Race panel (see [Race splits](#race-splits)).
- **Weapon:** a note asking you to scan again if your mods were scanned with the Job split the other way.
- **Gear and Body:** the Body types card with Gear for several bodies, Body priority and Check my collection (see [Body types](#body-types)).

**Reset to Recommended** puts one category back. **Reset all to Recommended** puts every category back, straight away without asking. It is greyed while nothing is customised. Nothing moves until you Sort and Apply.

**Select all splits** asks first. It turns on every gear, NPC, hair, body and emote split, weapons by job (scan again to take weapon-only mods out of Gear), the race split on every category that has one, and **Split by race**. Hands and feet get their own folders (the shared folder is turned off). Folder names, creator levels, Group by and priorities stay as they are. **Select all** confirms. **Cancel** or **Escape** changes nothing.

While a scan or an Apply runs, every control here is greyed with the reason. The mode switch and ? still work.

Before 0.7.1.0 there was one checkbox per split. Your ticks carried over when you updated, so nothing moved.

#### NPC name match

A mod is filed as an NPC when its files say so (NPC keys, child models) or its title matches a known NPC, enemy or boss name. **NPC name match** (Advanced, NPC category) decides which wins:

- **After the mod's files (recommended).** Face, Hair, Body, Gear and similar files decide first. The title only decides mods whose files show nothing or only skin textures, and it picks the NPCs, Enemies or Bosses folder for mods that are already NPCs. A hair mod called "Rose Garden" stays Hair, even though that's a boss name. A skin-only mod called "Zenos Skin" is filed as an NPC.
- **Before the mod's files.** The title always wins, as in earlier versions. The "Rose Garden" hair mod goes to NPCs/Bosses.
- **Never by name.** Titles are ignored, so NPC mods get no NPCs, Enemies or Bosses folder. "Zenos Skin" stays Skin, and a mod with NPC files goes to the NPC root.

![Advanced with NPC selected and marked Custom: the Kind split, the example path NPC / Bosses / Thor / Proto Carbuncle, and the NPC name match dropdown set to Before the mod's files with its description and two examples](images/sort-advanced-npc.png)

The setting is used when you scan, so scan again after changing it. Choosing anything but the recommended option marks the NPC category Custom. Reset to Recommended puts it back.

#### The splits

A new install starts on the Recommended layout. Race splits stay off until you turn on Split by race. Weapons by job is off. Updating from an earlier version keeps your ticks, so nothing moves.

**Gear: Equipment slot** files gear into `Gear/Feet`, `Gear/Head` and so on when the slot is clear. A mod that is a real multi-piece outfit, or has no slot evidence, goes in plain `Gear`. The Export on Review Changes shows how many mods resolved, were ambiguous or had no evidence, which is the quickest way to see why a mod landed somewhere.

**Gear: Body type** files gear under the body it was made for, such as `Gear/Bibo+/Top`. The body comes before the slot, so everything for one body sits together. With only this split on, you get `Gear/Bibo+`.

**Numbered gear folders.** With both gear splits on, `Gear/` is numbered: `00. Sets` (outfits and gear with no single slot), `01. Head`, `02. Top`, `03. Hands`, `04. Legs`, `05. Feet`, `06. Ears`, `07. Neck`, `08. Wrists`, `09. Rings`, then one folder per body from `10.` in Body priority order, such as `10. Rue+` and `11. Bibo+`. Each body folder has the same numbered slot folders (`10. Rue+/02. Top`). Only bodies that have gear get a folder. Changing Body priority renumbers them.

**Gear: Hands and feet in one shared folder** (needs Equipment slot, and only matters with Body type on) puts gloves, gauntlets, boots and nails under `Gear/03. Hands` and `Gear/05. Feet` instead of under each body, since they fit most bodies. Tops, legs and sets still go under their body.

**NPC: Kind** files NPC mods in `NPC/NPCs`, `NPC/Bosses` or `NPC/Enemies`. Off, every NPC mod goes straight in `NPC`.

**Hair: Hair number** files a hair mod under the vanilla hair number it replaces, such as `Hair/115`, when it targets exactly one number. A mod with several numbers, or whose files can't be read, stays in `Hair`. The numbers come from the mod's configuration, not its name, and are padded to three digits (`Hair/002`) so Penumbra lists them in order. Numbers of 1000 or more aren't padded.

![Advanced with Hair selected: the Race and Hair number splits numbered 1 and 2, the example path Hair / Viera / 115 / Bizu / Imeris - Solar, Priority race set to a Miqo'te option, Midlander fallback ticked, and the Race panel with Split by race, Send multi-race mods to Multi-race and a Race priority of Miqo'te then Au Ra](images/sort-advanced-hair.png)

Two controls apply only while Hair number is on:

- **Priority race.** Pick a race and gender. A hair mod that uses exactly one number for that race goes under it, whatever the other races use. A mod using 169 for most races and 3 for Viera goes to `Hair/3` with Viera female chosen.
- **Midlander fallback.** When a mod uses different numbers across races, this uses the Midlander number if male and female Midlanders agree.

A mod that still doesn't resolve to one number stays in plain `Hair`.

#### Race splits

The race splits are Race in Hair, Face and Skin, Eyes by race in Face, and Tails, ears and horns by race and Racial scaling by race in Body. Their shared settings are in the **Race** panel under those categories. **Split by race** is the master switch. It's off by default and greyed under Creator grouping. All the race splits are on in Recommended, so turning the master on turns them all on. Turn one off in its category to leave it alone. If you used the old Split hair by race box, the update turns the master on with only Hair's race split on.

Folders are by race, never by gender: Midlander, Highlander, Elezen, Miqo'te, Roegadyn, Lalafell, Au Ra, Hrothgar and Viera, such as `Face/Viera`. A mod for one race goes under it. A mod for several races goes to `Multi-race` while **Send multi-race mods to Multi-race** is ticked. Untick it and the mod goes under the highest race it covers in **Race priority** (arrows to reorder, Remove, Add a race). A race you don't rank never wins. A mod with no race found, or one that couldn't be read, always goes to `Multi-race`. With Hair number on, the number goes below: `Hair/Viera/115`.

Eyes puts iris-only face mods under `Face/Eyes/<race>`. Face paint is never split, because its files carry no race. Tails, ears and horns and Racial scaling need Body's Part and body type split. A mod made only of racial scaling is filed under Gear unless Racial scaling is ticked, which sends it to `Body/03. Racial Scaling/<race>`. Race is read when you scan, so scan again after updating. Race priority is separate from Priority race under Hair, which only picks the hair number.

#### Body types

**Body: Part and body type** files body replacers under their own body. It's separate from Gear's Body type, so you can split one kind and not the other. With it on, the Body folder is numbered: `00. Skeleton`, `01. Physics` and `02. Tails, Ears and Horns` are shared and sit on top (plus `03. Racial Scaling` when that split is on). Your bodies follow from `10.` in Body priority order, each holding `00. Replacer`, `01. SFW` (clothing that covers the body, like lingerie) and `02. Hands and Feet`, for example `Body/10. Rue+/01. SFW/<mod>`. A mod that isn't clearly a part stays in Replacer. A body mod with no body stays in `Body`.

![Advanced with Body selected: the Part and body type, Tails, ears and horns by race and Racial scaling by race splits numbered 1 to 3, the example path, the Race panel, and the Body types card with Gear for several bodies, First-choice body, Check my collection and the full priority order](images/sort-advanced-body.png)

**How the body is found.** The plugin reads the mod's option group names, option names and the first folder of its file paths, then its name, then the library folder it sits in. For body mods the order flips: the mod's own name wins, because a body replacer often has options for other bodies it's only compatible with ("Yet Another Body+" ships a Bibo+ option and is still a YAB mod). It knows 30 bodies and 120 ways of writing them, including `Bibo+`, `Rue+`, `YAB`, `TnF`, `TF3`, `TBSE` and `Neolithe`. Variants go with their parent, so a TBSE-X mod lands in `Gear/TBSE`.

Only gear a body reshapes is looked at: Top, Hands, Legs and Feet. Weapons, hats, earrings, necklaces, bracelets and rings never get a body folder, so a weapon called "Artemis Bow" doesn't end up under the Artemis body. A mod with no body gets no body subfolder. A mod that only has a body's name in its title can be filed under it by mistake, but Review Changes shows every move first, so one wrong guess is one line to fix.

**Body priority** (collapsed section in the Body types card) holds:

- **Gear for several bodies.** This only matters for gear whose own files name two or more bodies. It has three options. **Pick one by priority** (default) files the mod under the highest body in your priority list. **Multi-body folder** puts it in a shared `Multi-body` folder beside the body folders. **Plain slot folders** gives it no body folder, only the ordinary slot folders. Only the mod's own files count. A title that merely mentions a second body never makes a mod multi-body.
- **First-choice body**, the top of your priority list.
- **Check my collection**, which reads the mods enabled in your active collection (or Penumbra's selected collection if that isn't available) and counts only body replacers. If exactly one body is enabled, it names it and offers **Make first choice**. With none or several, it says so and changes nothing. It counts from metadata and can't prove which body's files win in game, because mod priority and options can still decide that.
- **Full priority order**, with arrows and **Reset to default**.

To add a body the plugin doesn't know, or fix one it has wrong, create `body-type-list.json` in the configuration folder. Give your entry the same `Label` as a body already in the list and yours replaces it. That is also how you remove a spelling that turns out to be wrong. The file is only read if it exists, and the log says so if part of it can't be used.

#### Other splits

**Animation: Emote** (on in Recommended, greyed under Creator grouping) splits `Animation and VFX/Emotes`. One emote goes to `Emotes/<emote name>`, several go to `Emotes/Multiple`, facial expressions only (Endure, Ponder, Reflect, Big Grin) go to `Emotes/Expressions`, and a mod with no emote name goes to `Emotes/Undetermined`. Expressions are ignored when the mod has another emote too. Templates and the workbook export don't follow this yet.

**Weapon: Job** (off in Recommended, on in Select all splits) needs a rescan after you change it, and the Weapon editor reminds you. With it on, a weapon-only mod (its files replace a weapon model and no gear or accessory) is filed under Weapon instead of Gear, in `Weapon/<job>`, such as `Weapon/SAM`. A weapon that comes with a bracelet or a set stays in Gear. The job comes from the game's item data, in your client language. A class files with its job (a Gladiator sword is `PLD`). An Arcanist book, an item several jobs share, or items that disagree go in `Weapon/Multiclass`. A weapon matching no job stays in `Weapon`. Turn it off and scan again to put weapons back in Gear. It's kept only in the category layouts, so an older plugin version you go back to forgets it.

**If you updated from before the numbered gear and three-digit hair folders:** the first sort moves those folders once, and History restores the old layout. Template `folderLabels` and folder protection rules that name the old subfolders (`Gear/Legs`, `Hair/2`) no longer match.

#### The Rules card

In Advanced only, between the layout card and Auto sort, **Rules (N)** holds your sort rules: lines such as `author = 'Ann' -> Ann's mods` that file particular mods in a folder you choose, ahead of everything above. **Add rule** adds an empty line. Each line has a tick box, the text box, **Up** and **Dn** to reorder, and **X** to delete, with its status underneath. Rules still apply when you sort from Recommended. The language and every detail are in [Sort rules](#sort-rules).

#### Auto sort and the new-mod popup

The **Auto sort** card is on both screens, collapsed by default. It sets what happens when mods are installed while the game runs:

- **When new mods are installed:** **Ask** (default) shows the new-mod popup. **Sort automatically** sorts and applies new loose mods without asking, and falls back to the popup above 20 at once. **Do nothing** ignores them.
- **Show a popup when new mods are found:** untick it and a chat line replaces the popup. It does nothing under Do nothing. It's the same setting as the popup's **Don't show this popup** box.

**The new-mod popup.** Penumbra puts a new mod loose at the top of the library. The popup asks, for example, "2 new mods are loose in the root. Sort them?" It warns when sorting would throw away an unapplied sort (sorting rescans first) or this session's unprotect choices for Heliosphere and Proteus mods. Its buttons:

- **Sort now** rescans, sorts only the new root mods with your saved settings (rules included) and opens **Confirm sort**, which lists each mod and its new folder. There, **Apply** moves them (undo from History), **Review first** opens Review Changes, and **Cancel** discards the sort.
- **Review first** opens Review Changes.
- **Not now** keeps them pending.

Heliosphere and Proteus mods follow their mode on the Protect tab, never a setting of their own. In **Protected** mode (default) there is nothing to sort, so a notice replaces the question ("1 new Heliosphere mod added. Heliosphere mods are Protected, so it stays where it is.") with **Open Protect tab** and **OK**. If the same batch has ordinary mods too, the usual question appears with an extra line about the tool mods and an **Open Protect tab** button. In the other two modes, the new tool mods are offered like any other and Confirm sort marks them `(Heliosphere)` or `(Proteus)`. Turning the popup off, or choosing Do nothing, silences this notice too.

#### The result in Penumbra

These are Penumbra's own Mods tab after a Sort and Apply with Group by on Type then creator, the numbered gear and body folders, the race split and the hair number split on.

![Penumbra's Mods tab: Gear/07. Neck, 08. Wrists and 09. Rings with creator folders, then Gear/10. Rue+/00. Sets with one folder per creator; on the right the mod Variant Miqotes v2 with the Mod Path Body/03. Racial Scaling/Miqo'te/Sel/Variant Miqotes v2](images/result-racial-scaling.png)

Numbered gear folders: the shared slot folders (`07. Neck`, `08. Wrists`, `09. Rings`), then the first body, `10. Rue+`, with its own `00. Sets` and a folder per creator. On the right, a racial scaling mod at `Body/03. Racial Scaling/Miqo'te/Sel/Variant Miqotes v2`.

![Penumbra's Mods tab: Gear/15. Rox+ and 16. TBSE with 00. Sets, 02. Top and 04. Legs, then Hair/Miqo'te/002 and 115, and Hair/Multi-race with 108, 115, 137 and 169](images/result-gear-hair.png)

Further down: more bodies (`15. Rox+`, `16. TBSE`) with only the slot folders they have mods for. Hair is split by race and then by number (`Hair/Miqo'te/115/...`). Hair made for several races sits under `Hair/Multi-race/<number>`.

![Penumbra's Mods tab: NPC/Bosses and NPC/NPCs with creator folders, a Proteus Upscales folder holding Gear/10. Rue+/02. Top, 03. Hands, 04. Legs and 05. Feet, then Skin/Miqo'te, The Dollhouse, and the Proteus mod at the root](images/result-npc-proteus.png)

NPC mods split by kind (`NPC/Bosses`, `NPC/NPCs`). With Proteus on **Sort inside their folder**, its mods stay under `Proteus Upscales` and are sorted beneath it. The `Proteus` managed mod is at the root, where **Place the Proteus managed mod at the root** puts it.

![Penumbra's Mods tab: an Akako folder holding Body/02. Tails, Ears and Horns/Miqo'te, Face/Eyes/Miqo'te, Face/Miqo'te, Gear/06. Ears, Gear/10. Rue+/03. Hands and Skin/Midlander, followed by the Animation and VFX folder with Animation, Battle Animation and Emotes](images/result-akako-folder.png)

A folder kept as the top level with Protect > Sort inside folders: the mods in `Akako` are sorted beneath it with the same layout as everything else (`Akako/Face/Eyes/Miqo'te/...`). Below it, `Animation and VFX` with `Animation`, `Battle Animation` and `Emotes`.

#### Manual assignment

A collapsed section at the bottom of the tab, on both screens, puts specific mods in a folder you choose. Its **Search mods** box filters the list. Check the mods you want (protected mods never appear), type a **Destination folder** and click **Assign N selected mods**. Each mod's proposed path becomes `{destination}/{ModName}`. Unlike Sort, this doesn't renumber name clashes: two mods with the same name in one folder show as a path collision on Review Changes.

A summary line says how many were assigned and how many skipped (for example, a mod that stopped being eligible, or an empty folder box). Your checked mods survive changes to the search box, so you can filter, check some, clear the filter and check more.

### Review Changes

![Review Changes: current and proposed paths side by side, the Workbook group, Apply, the collapsed-by-default Diagnostics section, and Orphaned Folders below](images/review-changes.png)

This is where you commit. Everything before it can be undone by doing nothing.

#### The validation line and the table

The top line shows the validation result. **Protected mod changed** and **path collision** errors are listed in red, and Apply stays disabled while any exist. The table shows every mod's current path beside its proposed path, so you can read the whole change first.

- **Protected mod changed:** something gave a mod you protected a new path. Protection should make that impossible, so treat it as a bug.
- **Path collision:** two mods would end up at the same path. Penumbra would reject or mangle one, so the plugin stops first.

**Protect & Skip All Blocking Mods** fixes both in one click. Every blocking mod gets its proposed path reset to its current path and is protected.

#### Apply

Apply is disabled while any validation issue exists. Clicking it shows how many mods will move. Confirming moves every mod whose proposed path differs from its current path.

The result shows a succeeded and a failed count, with Penumbra's error code for each failure, for example `PathRenameFailed`. If some failed, **Show failed mods** opens a window naming each mod, the reason Penumbra gave and the path it was moving to. Apply saves a snapshot of your library just before it runs, so you can always go back (see History).

**Apply** sits below the Workbook group, in the plugin's purple.

#### Workbook

The **Workbook** group holds the Excel round trip:

- **Export mode** sets the workbook's Destination column. **As is** writes each mod's current folder, which suits writing the layout yourself. **As suggested by Sort** writes the folders the last Sort staged, with every Sort setting applied. It is greyed out until you press Sort, and again when your Sort settings change or you stage paths another way (a template, a manual move, a protection change, an import). Protected mods always get a blank Destination, which means "leave alone" on import. So do top-level mods in As is.
- **Export Workbook** writes `organizer-workbook.xlsx` for this library. **Open Workbook** opens it. A workbook from another Penumbra library is refused.
- **Import Workbook** applies the per-mod destination folders from an `.xlsx` this plugin exported, as proposed paths. Use it to hand-edit an assignment list in Excel first. It needs a scan loaded and nothing staged, and is greyed while a scan runs. A summary appears afterwards with moves ready for review, unchanged rows, stale rows, rows blocked by errors, and how many mods used each custom category. A cell you didn't touch comes back as exported.

**Your own categories and tokens.** The **Category Mapping** sheet lists the sixteen built-in codes (1 to 16) under a red banner. Don't edit them. Edits are ignored with a warning. Add your own rows from 17 up: a number in `code` and a folder in `folder`, for example `17` and `Face/Sculpts`. Then type `17` in a mod's Destination instead of the whole path, and `17/Thor` becomes `Face/Sculpts/Thor`. The limit is 200 custom rows. A code used twice, a folder with `..`, an unknown token or a formula in these cells is an error that names the cell, and only the mods using that code are held back. After a clean import, the plugin remembers your rows and writes them into the next export.

A destination or mapping folder may use three tokens in any level. `{type}` is the mod's category folder (`Hair`, `Animation and VFX`, or `Review` for an unclassified mod, or your own folder if you renamed the category). `{creator}` is the creator folder the Sort tab uses. `{race}` is the race folder (`Viera`, `Multi-race`) for a mod that has one. `Mine/{type}/{creator}/test` becomes `Mine/Hair/Thor/test`. A token with nothing to fill in drops its level. Text around a token stays, so `By-{creator}` becomes `By-` for a mod with no creator. Tokens work in new-format workbooks only.

In the new format the built-in folders follow the Sort tab: code 13 is `Animation and VFX/VFX`, 15 is `Animation and VFX` and 16 is `Review`. If you renamed a category's folder, its code and `{type}` use your folder. A workbook exported before a rename says so on import ("code N now files under X (exported as Y)") instead of calling the code edited. Older workbooks still import, with the old meaning for codes 13, 15 and 16 and no tokens. The standalone app can't read the new format.

#### Diagnostics

A collapsed section:

- **Export** writes every mod's full field set plus the validation result to `organizer-export.txt` (overwritten each time). Each mod lists its detected body type, the evidence for it, and whether a tool manages it (`ManagedBy:`). If you have Gear mods, it adds a one-line slot-resolution summary. It's a snapshot to read, not to re-import.
- **Show Config File** opens Explorer with the plugin's settings file selected (your protected mods, folder rules and Sort choices).
- **Failed mods** opens the same window as the button beside the Apply result, for the latest Apply or Restore.
- **Create Diagnostic Dump** writes a text summary to `organizer-diagnostics.txt`: mod and protection counts, the last Apply, Restore and Folder Cleanup results (including one from a previous session), and the session's event log. **Show Dump File** opens it in Explorer. Attach this file when you report a problem.

#### Orphaned Folders

After your first scan, this section finds folder entries left in Penumbra's `organization.json` after a mod moved out.

**Re-read organization.json** (with a "Last read" time beside it) reads the file from disk. It does not ask Penumbra to refresh its live folder tree, so the count can look wrong right after a big Sort or Restore. If it does, move one folder in Penumbra's own window, or click Rediscover Mods, and re-read.

Plain empty folders are pre-checked. Folders with your own icon, colour or name override are unchecked for you to review, because deleting one throws that away. **Clean Up Selected Folders** removes the checked entries and makes its own backup. **Rollback Folder Cleanup** undoes it. Both are separate from Apply's history. Afterwards a banner reminds you to click Rediscover Mods in Penumbra's settings, because the plugin can't trigger that reload itself.

### History

![The History tab: snapshots with Restore and Delete](images/history.png)

The undo for everything the plugin does to your library.

Every Apply and every Restore saves a snapshot just before it runs, so both can be undone. You can also click **Create Backup** at any time, with an optional label. Do that before a big reorganisation you're unsure about. Each entry shows when it was saved, its label or a description such as "1723 mods moved", and how many mods it covers. History survives game restarts.

**Restore** opens a confirmation with an exact preview:

- how many mods will move to their snapshot path
- how many are already there
- how many, installed since, will go to the Penumbra root
- how many, uninstalled since, will be skipped

If any of those mods are protected or Heliosphere-managed, a warning says how many will move anyway. That is deliberate: **Restore ignores protection.** A snapshot records where your mods were, and current protection shouldn't stop you getting back. Only two things stop a mod: it's no longer installed (skipped), or Penumbra rejects the move (failed, with its error code). Confirming saves its own pre-restore snapshot first, so a restore can be undone too.

**Delete** removes a snapshot from the list. It doesn't touch your mods.

### Search

![The Search tab: filters, matching mods, and the changed items of the selected mod](images/search.png)

A read-only lookup: find any installed mod, enabled or not, by the game items it changes. It's independent of Sort and never moves or changes anything.

**Build/Refresh Index** scans your mods' changed items into a searchable index. This is separate from the Scan tab's scan, so click it once before searching and again after installing or removing mods. A summary shows the mod count, total changed items and a gear-slot breakdown, with the build time. It runs in the background with a progress line and Cancel, and is discarded if your mod list changes meanwhile.

Narrow the results with:

- **Mod name contains**, which matches the mod's name.
- **Item contains**, which matches the names of the items it changes.
- **Categories**, with an Unknown toggle for mods that didn't classify.
- **Slots**, shown when Gear is selected, with an Unresolved toggle for Gear mods whose slot couldn't be found.

The left pane lists matching mods as `Name (Author)`. Click one and the right pane lists its changed items. If a mod matched only through the name box, a red "Matched by mod name, not by item" note appears. A name hit is a coincidence of naming. An item hit is the real answer.

### Templates

![The Templates tab: an imported template and its preview against your library](images/templates.png)

A template is a layout someone else shared as a `.json` file. Importing one proposes where your mods would go. Mods you and the author both have land in the folder they chose, and everything else is placed by the fallback strategy they picked, using their folder names.

#### Using someone else's template

1. Click **Import template file...**, or drop the file in the templates folder (**Open templates folder** shows where) and click **Refresh list**.
2. Select it in the list to see who made it and what it's for.
3. Click **Preview against my library**. You get how many of your mods matched, how many the fallback placed, and a tree of the resulting folders.
4. If it looks right, click **Apply this template to my proposals**, then check Review Changes and apply as usual.

Nothing is written to Penumbra until you apply from Review Changes. Good to know:

- A template never sees your mod list. It matches on mod names, so it only affects mods you have. Mods its author never had go to the fallback strategy.
- Matching ignores case, install suffixes like `_1_1_0`, and bracketed tags. A mod you renamed won't match and goes to the fallback.
- Protected mods never move. Heliosphere and Proteus mods follow the mode on the Protect tab.
- The fallback's hair and body splits use your settings. If the author ticked a hair or body split, it's turned on for mods the template doesn't mention, but your own hair race and body order apply. Templates made before these options existed behave as they always did.
- Rescanning after a preview discards the preview. Preview again before applying.

#### Sharing your own layout

**Export my layout as a template...** builds a template from your library.

![The template creator: name, fallback grouping and splits, then the folder and mod lists](images/templates-creator.png)

**A template contains a list of your mod names, and anyone you send it to can read it.** That's how an importer knows which of their mods you have an opinion about, but it means exporting is publishing. Take out any mod you wouldn't want a stranger or a friend to see on a list. The review screen is there for that, and you can't export without it:

1. Click **Export my layout as a template...**. It opens with everything included.
2. Give it a name, and optionally your name and a description.
3. Pick the **fallback grouping**, which is where an importer's mods go when your template says nothing about them. The choices match the Sort tab, including the gear, NPC, hair and body splits. Your choices are remembered.
4. Untick anything you'd rather not share. Unticking a folder unticks its mods. The search box narrows what you see, but **Include all** and **Exclude all** always apply to every mod.
5. Then **Save to templates folder**, which writes a `.json` you can send, or **Copy share code**, which copies the whole template to your clipboard as one line of text.

Good to know:

- Export uses where your mods are now, not proposals waiting on Review Changes. If you sorted but didn't apply, the template describes your old layout, and the screen says so.
- Saving closes the creator and reports "Saved as ..." on the list screen.
- Share codes only work for small templates. A chat message holds about 2000 characters, roughly a hundred mods. Past that the button is disabled and the screen shows the length. Send the file instead.
- Mods loose at the top level are left out, because a template only carries folders. The screen tells you how many.
- If two mods have names that match once suffixes and tags are stripped and sit in different folders, that name is left out and the screen says so. Exclude one to include the other.

### Help

![The Help tab: Discord, the guide in your browser, the guide as a PDF, the walkthrough, and the topic list](images/help.png)

Every explanation the plugin holds, at reading length instead of tooltip length. It has collapsible sections: what the plugin does, what is and isn't safe, one section per tab, what to do if an operation was interrupted, and where your files live. Each tab's section lists its controls with the same one-line explanation as the tooltip, so you can look up anything you hovered over.

Four buttons sit at the top:

- **Join the Discord for support** opens the Discord. It's the fastest place to get help and where releases and testing builds are announced.
- **Open the full guide in your browser** opens this guide for the release you're running, not the latest one.
- **Open the guide as a PDF** opens the same guide as a PDF, built from this document.
- **Show the walkthrough** reopens the eleven-step tour. While it runs, the window switches to the tab each step describes and outlines the controls to use. Four steps cover the Sort tab (Recommended, Advanced, Bodies and races, Rules), and the tour switches to the right screen and category and opens the collapsed sections. You can reopen it as often as you like.

The walkthrough runs once on first start. If you upgraded to 0.6.0 from an earlier version, it ran once for you too, because 0.6.0 replaced the whole Sort control and added this tab. Dismiss it and it won't return.

Nothing on this tab changes anything.

## Sort rules

Layouts decide where every kind of mod goes. Rules are for the exceptions: a creator whose mods you want together, a set you always keep in one place, everything whose name says "recolor". You write them in the **Rules** card on the Advanced screen.

### What a rule is

A rule is one line: a condition, an arrow `->`, and a folder.

    name contains 'hrothgar' and type = 'Body' -> Body/Hrothgar/{creator}

It reads: if the mod's name contains "hrothgar" and it's a Body mod, file it in `Body/Hrothgar/<its creator>`. The mod's own name is added at the end, so a body mod named "Strong Build" by Ann goes to `Body/Hrothgar/Ann/Strong Build`. To add a rule, open **Rules** in Advanced, press **Add rule** and type.

### How rules are applied

- **Top to bottom, first match wins.** For each mod, the first rule that is switched on, has no mistake and matches files it. Later rules aren't checked for that mod. The order is the priority, so put narrow rules above broad ones and use **Up** and **Dn** to move them.
- **A rule replaces the whole path.** The Sort's own layout (type folder, creator folder, numbered gear and body folders, race, hair number, emote folders) doesn't apply to a mod a rule filed, and it takes no number in the numbered folders.
- **Everything else sorts as usual.** A mod no rule matches gets the normal layout.
- **Protected mods are never touched.** Neither is the Proteus managed mod while **Place the Proteus managed mod at the root** is on.
- **Rules apply to every Sort:** the Sort button on either screen, What to sort on loose mods only (rules then apply to those mods only), and the automatic sort of new mods. They don't apply to a template's fallback sort, Manual assignment or a workbook import.
- **Untick a rule to switch it off.** It stays in the list and files nothing.
- **Saving.** Typed text saves when the box loses focus (or when you switch to Recommended). Adding, removing, moving or ticking saves at once. Rules are kept between sessions.
- **Limits:** 100 rules (at 100, Add rule is greyed and says "100 rules is the limit."), each at most 300 characters.
- **Sort again after a change.** Editing a rule moves nothing. Press Sort, then check Review Changes and Apply.

### The condition: SQL-like, but not SQL

If you've written a SQL query, the condition will look familiar. It follows the `WHERE` part of one, but it's much smaller, and you can't paste a SQL query in.

#### Fields

Every field is text. A value the plugin doesn't know is empty text, never "nothing".

| Field | What it holds |
| --- | --- |
| `name` | The mod's name, as Penumbra shows it. |
| `author` | The creator, as the Sort tab names its creator folder. Empty when the mod has no author. |
| `folder` | The folder the mod is in now, without its own name, such as `Gear/10. Rue+/02. Top/Ann`. Empty for a mod loose in the root. |
| `type` | The category's built-in folder name (see below). Renaming a category's folder doesn't change it. |
| `subtype` | The slot or kind inside a category (see below). Often empty. |
| `race` | What `{race}` gives: one race, or `Multi-race`. Empty for mods with no race (gear, weapons, body replacers). |
| `body` | The body type, such as `Bibo+` or `Rue+`. For Gear with Body type on, and Body with Part and body type on, it's the body your Body priority picks. Otherwise it's the one the scan found. Empty when there is none. |

**Values of `type`:** `Gear`, `Weapon`, `Face`, `Hair`, `Body`, `Skin`, `NPC`, `Minion`, `Mount`, `Pet`, `Ornament`, `Furniture`, `Sound`, `Animation and VFX` (animation and VFX share it) and `Review` (the Others category, and any mod that couldn't be classified). A weapon-only mod is `Weapon` only if it was scanned with Weapon's Job split on. Otherwise it's `Gear`.

**Values of `subtype`:**

- Gear: the slot when there's exactly one: `Head`, `Top`, `Hands`, `Legs`, `Feet`, `Ears`, `Neck`, `Wrists` or `Rings`. Empty for a multi-piece outfit or an unknown slot.
- NPC: `NPCs`, `Bosses` or `Enemies`.
- Hair: the hair number when the mod uses exactly one, without leading zeros (`115`, `2`, not `002`).
- Animation and VFX: `Emotes`, `Battle Animation`, `Animation` or `Other` for animations, and `VFX` for VFX.
- Everything else: empty.

**Values of `race`:** `Midlander`, `Highlander`, `Elezen`, `Miqo'te`, `Roegadyn`, `Lalafell`, `Au Ra`, `Hrothgar`, `Viera` or `Multi-race`. Only hair, face (including eyes), skin, tails, ears and horns, and racial scaling mods have one. It follows the Race panel's **Send multi-race mods to Multi-race** box and **Race priority**, and a mod whose race couldn't be found is `Multi-race`. It doesn't depend on the Split by race switch.

#### Operators

| Operator | Matches when the field... | Example |
| --- | --- | --- |
| `=` | is exactly the text | `type = 'Hair'` |
| `!=` | is not exactly the text | `author != 'Ann'` |
| `contains` | contains the text anywhere | `name contains 'recolor'` |
| `starts with` | begins with the text | `folder starts with 'Downloads'` |
| `ends with` | ends with the text | `name ends with 'v2'` |
| `in (...)` | is exactly one of the texts in the list | `subtype in ('Top', 'Legs')` |

Put `not` just before any operator to negate it: `name not contains 'nsfw'`, `type not in ('Gear', 'Hair')`, `folder not starts with 'Old'`.

#### Combining tests

Join tests with `and` and `or`, negate a whole test with `not` in front, and group with brackets:

    (author = 'Ann' or author = 'Bea') and not type = 'Gear' -> Friends/{type}

Without brackets, `not` binds tightest, then `and`, then `or`, as in SQL. So `author = 'Ann' or author = 'Bea' and type = 'Gear'` means "anything by Ann, or gear by Bea". When in doubt, add brackets.

#### Same as SQL

- Text goes in single quotes: `'abc'`. To put a quote inside the text, write it twice: `author = 'O''Brien'`, `race = 'Miqo''te'`.
- Keywords and field names ignore capitals: `NAME CONTAINS 'x'` and `name contains 'x'` are the same rule.
- `not` binds tightest, then `and`, then `or`. Brackets override.

#### Different from SQL

- **Text comparison ignores capitals.** `'hrothgar'` matches `Hrothgar`. Accents still count.
- **No wildcards.** Use `contains`, `starts with` and `ends with` instead of `LIKE '%x%'`. `%` and `_` are ordinary characters.
- **No NULL.** A missing author, race, subtype or body is empty text. Write `race = ''`, not `race IS NULL`.
- **Straight single quotes only.** Double and curly quotes are an error ("Use straight single quotes: 'abc'."). Watch for this when you paste a rule from chat or a document.
- **Not available:** `<>` (write `!=`), `LIKE`, `BETWEEN`, `IS`, numbers, `<` and `>`, functions, `ORDER BY`, subqueries and comments. Every value is quoted text, hair numbers included (`subtype = '115'`).

#### Empty text

`= ''`, `!= ''` and `in ('')` are allowed and test for a missing value: `author = ''` matches mods with no author, and `race != ''` matches mods that have a race. `contains ''`, `starts with ''` and `ends with ''` are rejected ("'contains' needs some text; an empty value would match everything."), because every text contains empty text.

### The folder

Everything after the arrow is the folder, written as a Penumbra path with `/` between levels. A `\` is read as `/`, and spaces around each level are trimmed. You don't need quotes: `-> Ann's mods` is fine. The mod's name is added at the end.

The folder can use three tokens in any level, in braces (not case sensitive):

| Token | Becomes |
| --- | --- |
| `{type}` | The category's folder as Sort uses it: `Gear`, `Animation and VFX`, `Review`, or your own folder if you renamed the category (`Equipment/Gear`). Unlike the `type` field, it follows the rename. |
| `{creator}` | The creator folder the Sort tab would use. Empty when the mod has no author. |
| `{race}` | The same as the `race` field. Empty for mods with no race. |

**An empty token drops its level.** If a level has only tokens and they all come out empty, the level disappears: `Skins/{race}/{creator}` gives `Skins/Miqo'te` for a Miqo'te skin with no author. Text around a token stays, so `By-{creator}` gives `By-` for a mod with no author.

**If the folder can't be built,** the mod stays where it is, and the scope line says so after the Sort, for example "1 left in place by rules: Rule 3 for "Glow Skin": Folder expands to nothing for this mod." That happens when every level comes out empty, when the folder uses an unknown token such as `{author}`, has a stray `{` or `}`, or isn't a valid relative path (a drive letter or `:`, a `.` or `..` level, or more than 260 characters). The rules list can't flag these while you type, because they depend on the mod, so check the scope line after sorting. The same messages appear in the Diagnostics export (`RulesUnplaced:`), which also names the rule that filed each mod (`StagedRule:`).

### Examples

The mods used here: "Medieval Dress", a Bibo+ top by Ann. "Imeris - Solar", a Viera hair by Bizu. "Glow Skin", a Miqo'te skin with no author. "Akako 4.0a dt", a Miqo'te face by Akako Ai. "Gaelicat Minion", a minion loose in the root with no author. Group by is Type then creator on the Recommended layout, so without rules "Medieval Dress" would go to `Gear/10. Bibo+/02. Top/Ann/Medieval Dress`.

**One creator in one folder.**

    author = 'Ann' -> Ann's mods

"Medieval Dress" goes to `Ann's mods/Medieval Dress`, and so does every other mod by Ann.

**Two slots together, still by creator.**

    type = 'Gear' and subtype in ('Top', 'Legs') -> Gear/Outfits/{creator}

"Medieval Dress" goes to `Gear/Outfits/Ann/Medieval Dress`, with no body or slot folder. A multi-piece outfit has an empty subtype, so it isn't matched and sorts as usual.

**One race's hair, without hair numbers.**

    type = 'Hair' and race = 'Viera' -> Hair/Viera/{creator}

"Imeris - Solar" goes to `Hair/Viera/Bizu/Imeris - Solar`. A hair made for Viera and Au Ra is `Multi-race` while Send multi-race mods to Multi-race is ticked, so this rule doesn't take it.

**An empty token collapses.**

    type = 'Skin' -> Skins/{race}/{creator}

"Glow Skin" goes to `Skins/Miqo'te/Glow Skin`, because with no author the `{creator}` level drops out. A Miqo'te skin by Ann goes to `Skins/Miqo'te/Ann/<name>`.

**A quote inside the text, and brackets.**

    race = 'Miqo''te' and (type = 'Face' or type = 'Hair') -> Miqo'te/{type}

"Akako 4.0a dt" goes to `Miqo'te/Face/Akako 4.0a dt`. The quote is doubled in the condition but written once in the folder. Without the brackets, the rule would also take every hair mod of any race, because `and` binds before `or`.

**A folder test that stops being true.**

    folder = 'Downloads' -> Inbox

This files every mod sitting directly in `Downloads` under `Inbox`, but it shows the amber warning. Once a mod is in `Inbox`, its folder is no longer `Downloads`, so the next Sort doesn't match it and sorts it as usual. Written as `folder in ('Downloads', 'Inbox') -> Inbox`, the rule keeps matching mods it already filed, and the warning goes away.

**Order matters when rules overlap.** With the first example above the second in the list, "Medieval Dress" goes to `Ann's mods`. Swap them with Up and Dn and it goes to `Gear/Outfits/Ann`.

### What the rules list tells you

Under each rule, a status line updates as you type:

- **A red message** when the rule has a mistake, with its position counted in characters from 0. For a misspelt field or operator it suggests the closest one: "Unknown field 'nmae'. Did you mean 'name'? (at 0)". A rule with a mistake files nothing, and the scope line says "Skipped Rule 2: ..." after a Sort.
- **"Wins for N mods"** for a good rule: how many mods it would file. Protected mods and mods an earlier rule already wins are left out, so the counts add up. It's recounted after a scan and when race or body settings change. "Off" shows for a switched-off rule.
- **An amber warning** when the rule tests `folder` and its own folder wouldn't pass its own condition (see the last example), or when its folder is inside a protected folder, so mods filed there would be treated as protected.

### Rules and the rest of the plugin

**Recommended.** Rules are edited only in Advanced but apply whichever screen you sort from. The example paths on Recommended don't show them.

**The workbook's "As suggested by Sort".** It writes the folders the last Sort staged, rule results included. Editing a rule's text, reordering, switching one on or off, or adding or deleting one (even a switched-off or broken one) greys it out until you press Sort again, so the workbook never describes rules you no longer have. For a rule that uses `race` or `{race}`, changing the race settings does the same. A root-only Sort (loose mods only) keeps the export available. It lists the loose mods' new folders and leaves every other mod where it is. Sorting a chosen set of mods (the new-mod sorts) switches it off until you press Sort again, and the Sort tab says why and how to turn it back on (scan, then sort again).

**Sort inside folders, and Heliosphere and Proteus in Sort inside mode.** A mod kept under such a folder stays under it when a rule files it. The rule's folder goes beneath that folder, and isn't added twice if it already starts with it. With `.Chars/Alice` as a sort-inside folder and a mod "Alice Nails" in it:

- `name contains 'nails' -> Nails` gives `.Chars/Alice/Nails/Alice Nails`.
- `name contains 'nails' -> .Chars/Alice/Nails` gives the same path.

Mods in that folder that no rule matches sort beneath it as usual. To leave everything in the folder exactly where it is, rules included, protect the folder on the Protect tab instead.

**Protection.** A protected mod is never matched or counted. A rule can't unprotect anything.

## Typical workflows

**First-time sort.** Scan, choose a grouping on the Sort tab (Recommended is a good start) and press Sort. Check the proposed paths on Review Changes, then Apply.

**New mods installed while the game runs.** Answer the new-mod popup with Sort now, check the list in Confirm sort, then Apply. Or set Sort > Auto sort to Sort automatically.

**New mods installed outside the game.** Scan again (protection carries over). Set What to sort to Only loose mods in the root if you only want the new ones filed. Press Sort, review, Apply.

**Changing one kind of mod's layout.** On the Sort tab, switch to Advanced, pick the category, change its folder, creator folder or splits, and watch the Example. Then Sort, review and Apply.

**Filing particular mods yourself.** In Advanced, open Rules, Add rule, write `condition -> folder` and wait for "Wins for N mods". Then Sort, review and Apply. See [Sort rules](#sort-rules).

**Hand-tuning in Excel.** On Review Changes, Export Workbook, edit the destinations in Excel, then Import Workbook on the same tab. Review again, then Apply.

**Protecting a folder but letting one subfolder sort.** On the Protect tab, click the parent folder's box until it shows a solid `[x]`, open it, then click the subfolder's box twice: once to give it its own rule, once more to make it `[-]`. Sort, and only that subfolder's mods are proposed for moving. If some mods in there are still protected by their own tick or by Heliosphere, use Unprotect N inside on that subfolder.

**Undoing an Apply, or going back further.** Open History and Restore the snapshot from just before the Apply (or any earlier one). Protection doesn't block this.

**After moving mods around inside Penumbra directly.** Scan, check Orphaned Folders on Review Changes, Clean Up Selected Folders, click Rediscover Mods in Penumbra, then Scan again to confirm.

**Finding which mod changes a given item.** Open Search, Build/Refresh Index, type part of the item name into "Item contains", then click a matching mod to see its changed items.

## Where files live

Everything the plugin writes is under Dalamud's per-plugin config folder:

- `organizer-history.json`: rollback snapshots. Apply, Restore and manual backups share this one history.
- `organizer-folder-backup.json`: Folder Cleanup's own rollback data.
- `organizer-export.txt`: the Diagnostics export.
- `organizer-diagnostics.txt`: the diagnostic dump.
- `organizer-workbook.xlsx`: the last exported workbook.
- `operations`: one record per Apply or Restore (the Failed mods window reads the newest).
- `npc-name-list.json`: the NPC, enemy and boss names. It's seeded on first run and updated by Refresh.

The plugin also reads `body-type-list.json` from this folder if you create one, to add bodies it doesn't know or correct one it has wrong. It never creates or writes it, and ignores it when absent.

Your protected mods and folders, the Sort tab's settings (category layouts, race and body priority, rules, Auto sort) and the Protect tab's tool modes live in the plugin's own Dalamud settings file instead (Show Config File on Review Changes opens it).

The plugin never writes inside Penumbra's own mod storage, except Folder Cleanup's edits to `organization.json` (see [TECHNICAL_SPEC.md](TECHNICAL_SPEC.md)).

## Known caveats

See [ROADMAP.md](ROADMAP.md) for current status.

- The child-race-variant NPC fix hasn't been confirmed against a real in-game library, and the NPC wiki-refresh path has no automated tests.
- Folder Cleanup detection can look stale right after a large Sort or Restore. See Review Changes for why and how to force a re-check.
- Hair numbers come from the mod's files and from the EST entries in its metadata. The EST value hasn't been confirmed in game to be the hair number. If a mod is filed under a number that isn't the hair it replaces, turn Hair's Hair number split off and report the mod name and both numbers on Discord.
- Body types are read from the mod's options and files first, then its name, then its library folder. A mod titled for one body whose options offer only other bodies files by its options, so some mods that filed by name before will move after a rescan. A mod whose config can't be read falls back to its name. A mod whose content and name never mention its body won't be filed under one. A mod that merely has a body's name in its title can still be filed under it: "Rue de la Paix" reads as a Rue+ garment. Look over the proposed paths before you apply. `artemis` is the one ordinary word kept on purpose, because it's the only name that body goes by.
- Folder names with a `+` (`Gear/Bibo+/Top`, `Body/Bibo+`) work in game. If a mod fails with `PathRenameFailed`, the Failed mods window names it and the path it wanted. The usual cause is another mod sitting exactly where a folder is needed, and the plugin moves such a mod aside first. The reverse isn't automatic: restoring a snapshot that moves such a mod back onto the path of a folder that still exists (the empty `Body/Bibo+` folder left behind) can fail the same way, because Penumbra keeps empty folders. Run Folder Cleanup on Review Changes to remove the empty folder, then restore again.
- Heliosphere and Proteus behaviour follows from how those tools find their mods (by directory, not Penumbra path), which is why moving their mods is safe in the two non-Protected modes. The Proteus controls have only been tried against test mods, not a real Proteus library. Tell us on Discord if something looks wrong.
