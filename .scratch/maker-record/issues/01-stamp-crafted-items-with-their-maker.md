# 01: Stamp crafted items with their maker

**Status:** ready-for-agent

**Blocked by:** None (can start immediately)

**Recommended model:** opus

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Maker's Mark (`E:\Coding\MakersMark`) and #25 depend on this library.

**What to build:** Set up the Maker Record library mod: project, About.xml, RimWorld Dev Tests adapter, and `translation.json` with English Keyed text. When a colonist crafts a weapon or piece of apparel, the item records the maker's faction, settlement and name. The info card shows the record, and it survives a save and reload. Items made before the mod loads show "maker unknown".

## Acceptance criteria

- [ ] The mod loads on RimWorld 1.6 with no DLC and no errors.
- [ ] A crafted weapon and a crafted piece of apparel each show faction, settlement and crafter name on the info card.
- [ ] The maker is stored as text, not a pawn reference, so the record outlives the crafter.
- [ ] The record is unchanged after a save and reload (harness case).
- [ ] Items that existed before the mod was added show "maker unknown".
- [ ] Player-facing text goes through Keyed translations.
