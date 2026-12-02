# 0.7.2.0 - gear for several bodies, NPC name match and a shorter guide

Nothing moves until you press Sort, look at the plan on Review Changes and press Apply. Please read **Upgrade note** below before your first scan.

## New
- **Gear for several bodies.** For gear whose own files name two or more bodies, you now choose what happens: file it under the highest body in your priority list (the default, as before), put it in a shared `Multi-body` folder, or skip the body folder and use plain slot folders. It is under Body priority on the Sort tab (Advanced, Gear or Body).
- **NPC name match.** A new setting on Advanced, NPC, with a worked example for each option. After the mod's files (the default) lets a mod's files decide first. Before the mod's files keeps the old behavior. Never by name ignores titles. Changing it marks the NPC category Custom, and the Sort tab tells you to scan again.
- **Reset all to Recommended on the Recommended screen.** The button now shows there when a category is customised. The three reset buttons (Reset all to Recommended on both screens, and Reset to Recommended on a category) now use the accent colour so they are easy to find.
- **A longer first-run tour.** The walkthrough now has eleven steps. Four cover the Sort tab (Recommended, Advanced, Bodies and races, Rules), and the tour switches to the right screen and highlights the controls.
- **A shorter, plainer user guide.** All screenshots are now from the game, and the sort rules reference has its own page, `docs/SORT_RULES.md`.

## Fixes
- A gear, face, hair, body or other typed mod (mount, minion, animation, furniture, sound) whose title matches an NPC, enemy or boss name is no longer filed as an NPC. The mod's files decide first. The title only helps skin-only or unclear mods.
- A root-only sort no longer switches off the workbook's "As suggested by Sort" export. The Sort tab now says when that export is off and how to turn it back on (scan, then sort again).
- The NPC name match dropdown no longer cuts off its label.

## Upgrade note
After updating, your next scan may classify previously name-matched mods as what their files say (Gear, Face, Hair, Body and so on). To keep the old behavior, choose **Before the mod's files** under NPC name match (Sort > Advanced > NPC) before scanning.
