# Changelog

<!-- Agent read route: read only the newest relevant release; locate older versions by searching `^## ` headings. -->

## 0.1.0 - 2026-12-02

### Added

- Weapons and apparel record who made them: the maker's name, settlement and faction. The info card shows all three, and items with no record, such as those made before the mod was added, show "maker unknown".
- Colonists' crafts are recorded when the bill finishes. The record is kept as text, so it survives a save and outlives the crafter.
- Gear on generated pawns and items in trader stock are credited to the faction that generated them and one of its settlements. Stock above the trader's tech level goes to a faction at the lowest tech level that could have built it.
- Dependent mods can change the credited faction, settlement and maker when an item is stamped, and can ask whether the colony made an item. The README documents the API.
