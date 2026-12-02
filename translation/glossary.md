# Maker Record translation glossary

Use these terms in every translation. Add a row before using a new recurring term.

Rows under "From vanilla" copy the game's own ChineseSimplified and Russian text exactly. They were read on 2026-12-02 from the RimWorld 1.7 Core language archives in `Data/Core/Languages`. The Source column names the Keyed key or the DefInjected path, so a later game update can be checked. Rows under "Mod terms" are this mod's own choices.

## From vanilla

| English | ChineseSimplified | Russian | Source |
| --- | --- | --- | --- |
| faction | 派系 | фракция | Keyed `Faction` |
| settlement | 定居点 | поселение | DefInjected WorldObjectDef `AttackedSettlement.label`, `AbandonedSettlement.label` |
| unknown | 未知 | неизвестно | Keyed `Unknown` |

## Mod terms

| English | ChineseSimplified | Russian | Notes |
| --- | --- | --- | --- |
| maker (the pawn who made an item) | 制作者 | изготовитель | The person, not a company. Use the same word in every key. |
| made by | 制作者 | изготовитель | Info card label; a noun label, not a verb phrase. |
| made in | 制作地 | место изготовления | Info card label for the settlement. |
| maker unknown | 制作者未知 | изготовитель неизвестен | Lower case in English and Russian, as the value cell of the info card. |

## Style

- **ChineseSimplified:** info card labels are short nouns with no trailing punctuation. Descriptions are one plain sentence ending in 。.
- **Russian:** labels start with a capital letter, as vanilla's stat labels do; values such as "неизвестно" stay lower case. Descriptions are one sentence ending in a full stop. Use neutral, non-gendered phrasing where possible ("изготовитель" covers any pawn).
