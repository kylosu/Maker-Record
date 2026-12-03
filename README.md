# Maker Record

Maker Record remembers who made each weapon and piece of apparel. When a colonist crafts one, the item keeps the maker's name, the settlement where it was made and the maker's faction. The item's info card shows all three. Items without a record, such as ones made before the mod was added, show "maker unknown".

Gear the game generates is credited too. Weapons and apparel on generated pawns, and items in trader stock, get the faction that made them, one of its settlements and a made-up maker name. Trader stock above the trader's tech level goes to a faction at the lowest tech level that could have built it.

Some items stay "maker unknown" on purpose, because there is no faction or settlement to credit. These are the gear of pawns with no faction, the starting gear of the player's colonists, stock from a ground trader with no faction, and items above every faction's tech level. Orbital trade ships with no faction credit a faction that could have built each item.

On its own the mod only adds those lines to the info card. It is a library for other mods, such as Maker's Mark.

## Installation

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3850181130), or copy the mod folder into `RimWorld/Mods`. Requires Harmony. Supports RimWorld 1.6 and 1.7.

## For mod authors

The package id is `kylemhb.makerrecord`. To depend on it, add it to your `About.xml` and load after it:

```xml
<modDependencies>
  <li>
    <packageId>kylemhb.makerrecord</packageId>
    <displayName>Maker Record</displayName>
  </li>
</modDependencies>
<loadAfter>
  <li>kylemhb.makerrecord</li>
</loadAfter>
```

Reference `MakerRecord.dll` from the mod's assemblies folder. Everything below is in the `MakerRecord` namespace.

### Read a record

```csharp
CompMakerRecord record = MakerRecords.Get(thing);   // null for anything that is not a weapon or apparel
if (record != null && record.HasRecord)
    Log.Message($"{record.MakerName}, {record.SettlementName}, {record.FactionName}");
```

The record holds text, so it stays valid after the pawn or faction is gone. Any of the three values can be null. `HasRecord` is false for the items listed above that stay "maker unknown".

### Did the colony make it?

```csharp
bool mine = MakerRecords.ColonyMade(thing);
```

True when a colonist of the player's faction crafted the item. False for gear a pawn was generated with, looted gear, trader stock, and anything without a record. Overrides cannot change this answer. The colony made an item even if an override credits someone else.

### Change the credited maker

Register an override to change the faction, settlement or maker name as an item is stamped. Overrides run every time a record is written, whether the item was crafted, generated or stocked by a trader.

```csharp
[StaticConstructorOnStartup]
public static class MyMod
{
    static MyMod()
    {
        MakerRecords.RegisterOverride(CreditMaster, priority: 10);
    }

    static void CreditMaster(MakerStamp stamp)
    {
        // stamp.Thing is the item. stamp.Crafter is the pawn who crafted it, and stamp.Faction is the maker's
        // faction. Either is null when the stamping path does not know it.
        if (stamp.Crafter == null || !stamp.Crafter.Faction.IsPlayer) return;
        var master = MyRoster.MasterFor(stamp.Thing.def);
        if (master == null) return;
        stamp.MakerName = master.Name;
        stamp.SettlementName = "Master's Forge";
    }
}
```

`MakerStamp` has settable `FactionName`, `SettlementName` and `MakerName`. Set a value to null to show it as unknown.

Overrides run by ascending `priority`, default 0. Overrides with the same priority run in registration order, which follows mod load order. Each one sees the names the earlier ones left, so the override that runs last has the final say. Use a high priority to override other mods and a low one to give way to them.

An exception inside an override is logged, and the stamp continues with the remaining overrides. `UnregisterOverride(handler)` removes one.

### Write a record

Mods that stamp items themselves call `MakerRecords.Stamp`. It is the only place a record's text is written, so overrides apply to your stamps too.

```csharp
MakerRecords.Stamp(thing, faction, crafterOrNull, factionName, settlementName, makerName);
MakerRecords.Stamp(thing, factionName, settlementName, makerName);   // when the faction and crafter are unknown
```

Passing the `Faction` and crafter lets overrides use them. Neither is saved. `Stamp` does not touch `ColonyMade`.

## Building from source

```
dotnet build Source/MakerRecord.csproj -c Release
```

`deploy.ps1` builds for 1.6 and 1.7 and copies the mod into the game's `Mods` folder.

## License

Released under the **GNU General Public License v3.0**. See [`LICENSE`](LICENSE) for the complete terms.

Commercial use is allowed. Distributed modified versions must remain under GPLv3 and make corresponding source available as required by the license.

## Links

Support me on Ko-fi.

[![Support me on Ko-fi](https://img.shields.io/badge/Support_me_on_Ko--fi-72a4f2?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/I7L525WMJ6)
[![GitHub Repository](https://img.shields.io/badge/GitHub-Repository-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/KyleMHB/Maker-Record)
