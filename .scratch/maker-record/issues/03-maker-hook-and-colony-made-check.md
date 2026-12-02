# 03: Maker hook and colony-made check

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Maker's Mark (`E:\Coding\MakersMark`) and #25 depend on this library.

**What to build:** Give other mods a public way to (a) choose the credited maker when an item is stamped, and (b) ask whether the player's colony made an item. Maker's Mark uses (a) to credit roster masters; #25 (Self-made and Gleaner memes) uses (b).

## Acceptance criteria

- [ ] A dependent mod can override the faction, settlement and maker name at stamping time; a harness case with a test override shows the overridden maker.
- [ ] "Did the colony make this?" returns true for colony crafts and false for looted, bought and generated gear (harness case).
- [ ] The API is documented in the README for dependent mods.
