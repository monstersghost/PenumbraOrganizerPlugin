# Sort rules

The full reference for sort rules. For the rest of the plugin, see the [User Guide](USER_GUIDE.md).

Layouts decide where every kind of mod goes. Rules are for the exceptions: a creator whose mods you want together, a set you always keep in one place, everything whose name says "recolor". You write them in the **Rules** card on the Advanced screen.

## What a rule is

A rule is one line: a condition, an arrow `->`, and a folder.

    name contains 'hrothgar' and type = 'Body' -> Body/Hrothgar/{creator}

It reads: if the mod's name contains "hrothgar" and it's a Body mod, file it in `Body/Hrothgar/<its creator>`. The mod's own name is added at the end, so a body mod named "Strong Build" by Ann goes to `Body/Hrothgar/Ann/Strong Build`. To add a rule, open **Rules** in Advanced, press **Add rule** and type.

## How rules are applied

- **Top to bottom, first match wins.** For each mod, the first rule that is switched on, has no mistake and matches files it. Later rules aren't checked for that mod. The order is the priority, so put narrow rules above broad ones and use **Up** and **Dn** to move them.
- **A rule replaces the whole path.** The Sort's own layout (type folder, creator folder, numbered gear and body folders, race, hair number, emote folders) doesn't apply to a mod a rule filed, and it takes no number in the numbered folders.
- **Everything else sorts as usual.** A mod no rule matches gets the normal layout.
- **Protected mods are never touched.** Neither is the Proteus managed mod while **Place the Proteus managed mod at the root** is on.
- **Rules apply to every Sort:** the Sort button on either screen, What to sort on loose mods only (rules then apply to those mods only), and the automatic sort of new mods. They don't apply to a template's fallback sort, Manual assignment or a workbook import.
- **Untick a rule to switch it off.** It stays in the list and files nothing.
- **Saving.** Typed text saves when the box loses focus (or when you switch to Recommended). Adding, removing, moving or ticking saves at once. Rules are kept between sessions.
- **Limits:** 100 rules (at 100, Add rule is greyed and says "100 rules is the limit."), each at most 300 characters.
- **Sort again after a change.** Editing a rule moves nothing. Press Sort, then check Review Changes and Apply.

## The condition: SQL-like, but not SQL

If you've written a SQL query, the condition will look familiar. It follows the `WHERE` part of one, but it's much smaller, and you can't paste a SQL query in.

### Fields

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

### Operators

| Operator | Matches when the field... | Example |
| --- | --- | --- |
| `=` | is exactly the text | `type = 'Hair'` |
| `!=` | is not exactly the text | `author != 'Ann'` |
| `contains` | contains the text anywhere | `name contains 'recolor'` |
| `starts with` | begins with the text | `folder starts with 'Downloads'` |
| `ends with` | ends with the text | `name ends with 'v2'` |
| `in (...)` | is exactly one of the texts in the list | `subtype in ('Top', 'Legs')` |

Put `not` just before any operator to negate it: `name not contains 'nsfw'`, `type not in ('Gear', 'Hair')`, `folder not starts with 'Old'`.

### Combining tests

Join tests with `and` and `or`, negate a whole test with `not` in front, and group with brackets:

    (author = 'Ann' or author = 'Bea') and not type = 'Gear' -> Friends/{type}

Without brackets, `not` binds tightest, then `and`, then `or`, as in SQL. So `author = 'Ann' or author = 'Bea' and type = 'Gear'` means "anything by Ann, or gear by Bea". When in doubt, add brackets.

### Same as SQL

- Text goes in single quotes: `'abc'`. To put a quote inside the text, write it twice: `author = 'O''Brien'`, `race = 'Miqo''te'`.
- Keywords and field names ignore capitals: `NAME CONTAINS 'x'` and `name contains 'x'` are the same rule.
- `not` binds tightest, then `and`, then `or`. Brackets override.

### Different from SQL

- **Text comparison ignores capitals.** `'hrothgar'` matches `Hrothgar`. Accents still count.
- **No wildcards.** Use `contains`, `starts with` and `ends with` instead of `LIKE '%x%'`. `%` and `_` are ordinary characters.
- **No NULL.** A missing author, race, subtype or body is empty text. Write `race = ''`, not `race IS NULL`.
- **Straight single quotes only.** Double and curly quotes are an error ("Use straight single quotes: 'abc'."). Watch for this when you paste a rule from chat or a document.
- **Not available:** `<>` (write `!=`), `LIKE`, `BETWEEN`, `IS`, numbers, `<` and `>`, functions, `ORDER BY`, subqueries and comments. Every value is quoted text, hair numbers included (`subtype = '115'`).

### Empty text

`= ''`, `!= ''` and `in ('')` are allowed and test for a missing value: `author = ''` matches mods with no author, and `race != ''` matches mods that have a race. `contains ''`, `starts with ''` and `ends with ''` are rejected ("'contains' needs some text; an empty value would match everything."), because every text contains empty text.

## The folder

Everything after the arrow is the folder, written as a Penumbra path with `/` between levels. A `\` is read as `/`, and spaces around each level are trimmed. You don't need quotes: `-> Ann's mods` is fine. The mod's name is added at the end.

The folder can use three tokens in any level, in braces (not case sensitive):

| Token | Becomes |
| --- | --- |
| `{type}` | The category's folder as Sort uses it: `Gear`, `Animation and VFX`, `Review`, or your own folder if you renamed the category (`Equipment/Gear`). Unlike the `type` field, it follows the rename. |
| `{creator}` | The creator folder the Sort tab would use. Empty when the mod has no author. |
| `{race}` | The same as the `race` field. Empty for mods with no race. |

**An empty token drops its level.** If a level has only tokens and they all come out empty, the level disappears: `Skins/{race}/{creator}` gives `Skins/Miqo'te` for a Miqo'te skin with no author. Text around a token stays, so `By-{creator}` gives `By-` for a mod with no author.

**If the folder can't be built,** the mod stays where it is, and the scope line says so after the Sort, for example "1 left in place by rules: Rule 3 for "Glow Skin": Folder expands to nothing for this mod." That happens when every level comes out empty, when the folder uses an unknown token such as `{author}`, has a stray `{` or `}`, or isn't a valid relative path (a drive letter or `:`, a `.` or `..` level, or more than 260 characters). The rules list can't flag these while you type, because they depend on the mod, so check the scope line after sorting. The same messages appear in the Diagnostics export (`RulesUnplaced:`), which also names the rule that filed each mod (`StagedRule:`).

## Examples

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

## What the rules list tells you

Under each rule, a status line updates as you type:

- **A red message** when the rule has a mistake, with its position counted in characters from 0. For a misspelt field or operator it suggests the closest one: "Unknown field 'nmae'. Did you mean 'name'? (at 0)". A rule with a mistake files nothing, and the scope line says "Skipped Rule 2: ..." after a Sort.
- **"Wins for N mods"** for a good rule: how many mods it would file. Protected mods and mods an earlier rule already wins are left out, so the counts add up. It's recounted after a scan and when race or body settings change. "Off" shows for a switched-off rule.
- **An amber warning** when the rule tests `folder` and its own folder wouldn't pass its own condition (see the last example), or when its folder is inside a protected folder, so mods filed there would be treated as protected.

## Rules and the rest of the plugin

**Recommended.** Rules are edited only in Advanced but apply whichever screen you sort from. The example paths on Recommended don't show them.

**The workbook's "As suggested by Sort".** It writes the folders the last Sort staged, rule results included. Editing a rule's text, reordering, switching one on or off, or adding or deleting one (even a switched-off or broken one) greys it out until you press Sort again, so the workbook never describes rules you no longer have. For a rule that uses `race` or `{race}`, changing the race settings does the same. A root-only Sort (loose mods only) keeps the export available. It lists the loose mods' new folders and leaves every other mod where it is. Sorting a chosen set of mods (the new-mod sorts) switches it off until you press Sort again, and the Sort tab says why and how to turn it back on (scan, then sort again).

**Sort inside folders, and Heliosphere and Proteus in Sort inside mode.** A mod kept under such a folder stays under it when a rule files it. The rule's folder goes beneath that folder, and isn't added twice if it already starts with it. With `.Chars/Alice` as a sort-inside folder and a mod "Alice Nails" in it:

- `name contains 'nails' -> Nails` gives `.Chars/Alice/Nails/Alice Nails`.
- `name contains 'nails' -> .Chars/Alice/Nails` gives the same path.

Mods in that folder that no rule matches sort beneath it as usual. To leave everything in the folder exactly where it is, rules included, protect the folder on the Protect tab instead.

**Protection.** A protected mod is never matched or counted. A rule can't unprotect anything.
