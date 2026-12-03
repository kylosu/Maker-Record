Every weapon and piece of apparel in your game remembers who made it, where, and for which faction.

Maker Record is a library for other mods, such as Maker's Mark. On its own it changes no gameplay and only adds three lines to the info card of weapons and apparel.

[b]Mod version:[/b] 0.1.0
[b]Game versions:[/b] RimWorld 1.6 and 1.7
[b]Languages:[/b] English, 简体中文 (Simplified Chinese), Русский (Russian)

[h2]Crafted gear[/h2]

When a colonist finishes a bill for a weapon or piece of apparel, the item keeps the crafter's name, the settlement where it was made and the crafter's faction. Open the item's info card to see them as "Made by", "Made in" and "Maker's faction".

The record is stored as text, so it survives a save and still names the crafter after they die or leave.

[h2]Raider gear and trader stock[/h2]

Weapons and apparel on generated pawns, and items in trader stock, are credited to the faction that generated them, one of its settlements and a maker from that faction. Stock above the trader's tech level goes to a faction at the lowest tech level that could have built it, so a tribal trader's rifle comes from an industrial faction.

Some items show "maker unknown" because there is nothing to credit: gear on pawns with no faction, your starting colonists' gear, stock from a ground trader with no faction, and items above every faction's tech level.

[h2]For mod authors[/h2]

Other mods can read an item's record, ask whether your colony made it, and change the credited faction, settlement or maker as items are stamped. The API and examples are in the README on GitHub.

[h2]Requirements and compatibility[/h2]

[list]
[*]Requires Harmony.
[*]Safe to add to an existing save. Gear you already own shows "maker unknown".
[*]The mod does not touch combat, so Combat Extended is not affected.
[/list]

[h2]License[/h2]

Released under the GNU General Public License v3.0. Commercial use is allowed. Distributed modified versions must remain under GPLv3 with corresponding source available as the license requires.

[h2]Links[/h2]

Support me on Ko-fi, or ask about my mods on Discord.

[url=https://ko-fi.com/I7L525WMJ6][img]https://img.shields.io/badge/Support_me_on_Ko--fi-72a4f2?style=for-the-badge&logo=kofi&logoColor=white[/img][/url]
[url=https://discord.gg/jSdyTbSYWQ][img]https://img.shields.io/badge/Discord-Join_the_server-5865F2?style=for-the-badge&logo=discord&logoColor=white[/img][/url]
[url=https://github.com/KyleMHB/Maker-Record][img]https://img.shields.io/badge/GitHub-Repository-181717?style=for-the-badge&logo=github&logoColor=white[/img][/url]

To report a problem, post in the comments with your Player.log file and your mod list.
