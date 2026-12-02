# 02: Stamp generated pawn gear and trader stock

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Maker's Mark (`E:\Coding\MakersMark`) and #25 depend on this library.

**What to build:** Weapons and apparel generated on raiders, visitors and other world pawns, and items in trader stock, get a maker record from the faction and settlement that generated them. Trader stock above the trader faction's tech level is credited to a faction that could have built it, or "maker unknown".

## Acceptance criteria

- [x] Raider gear shows the raiding faction and a settlement of that faction.
- [x] Trader stock shows a maker; stock above the trader's tech level is credited to a capable faction or shows "maker unknown".
- [x] A `perf.*` case times generating a 60-pawn raid with stamping on, at a stated budget.

## Perf budget

`perf.raid-60-pawns` generates raids of 60 or more pawns (71 to 81 in practice) with stamping on. Generation takes about 30 ms; stamping added 1 to 5 ms across runs. Budget: 25 ms added per raid, five times the worst measurement so noise and slower machines pass, and still below the generation cost it rides on.
