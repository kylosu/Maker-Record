# 02: Stamp generated pawn gear and trader stock

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Maker's Mark (`E:\Coding\MakersMark`) and #25 depend on this library.

**What to build:** Weapons and apparel generated on raiders, visitors and other world pawns, and items in trader stock, get a maker record from the faction and settlement that generated them. Trader stock above the trader faction's tech level is credited to a faction that could have built it, or "maker unknown".

## Acceptance criteria

- [ ] Raider gear shows the raiding faction and a settlement of that faction.
- [ ] Trader stock shows a maker; stock above the trader's tech level is credited to a capable faction or shows "maker unknown".
- [ ] A `perf.*` case times generating a 60-pawn raid with stamping on, at a stated budget.
