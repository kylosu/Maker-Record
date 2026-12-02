using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakerRecord;

/// <summary>Reads and writes maker records, and puts the record comp on every weapon and apparel def at startup.</summary>
[StaticConstructorOnStartup]
public static partial class MakerRecords
{
    static MakerRecords()
    {
        // In code rather than an XML patch, so modded weapons and apparel are covered too. Defs are resolved by now; a comp
        // added to def.comps applies to every item made or loaded afterwards, and saved items without the data load empty.
        int added = 0;
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!(def.IsWeapon || def.IsApparel) || !typeof(ThingWithComps).IsAssignableFrom(def.thingClass)) continue;
            def.comps ??= new System.Collections.Generic.List<CompProperties>();
            if (def.comps.Any(c => c.compClass == typeof(CompMakerRecord))) continue;
            def.comps.Add(new CompProperties(typeof(CompMakerRecord)));
            added++;
        }
        Log.Message($"[Maker Record] Added the maker record to {added} weapon and apparel defs."); // not translated
    }

    /// <summary>The item's maker record, or null when the item can't hold one (not a weapon or apparel).</summary>
    public static CompMakerRecord Get(Thing thing) => (thing as ThingWithComps)?.GetComp<CompMakerRecord>();

    /// <summary>True when a colonist of the player's faction crafted the item.</summary>
    public static bool ColonyMade(Thing thing) => Get(thing)?.ColonyMade ?? false;

    /// <summary>
    /// Writes the maker's faction, settlement and name to the item's record, after the registered overrides have had their say.
    /// Every stamping path calls this (or the overload with the faction); it is the only place a record's text is written.
    /// Does nothing for an item without the record comp.
    /// </summary>
    public static void Stamp(Thing thing, string factionName, string settlementName, string makerName) =>
        Stamp(thing, null, null, factionName, settlementName, makerName);

    /// <summary>
    /// As <see cref="Stamp(Thing, string, string, string)"/>, also telling the overrides which faction the item is credited to
    /// and which pawn crafted it, where the caller knows them (either may be null).
    /// </summary>
    public static void Stamp(Thing thing, Faction faction, Pawn crafter, string factionName, string settlementName, string makerName)
    {
        var record = Get(thing);
        if (record == null) return;
        var stamp = new MakerStamp(thing, faction, crafter, factionName, settlementName, makerName);
        ApplyOverrides(stamp);
        record.SetText(stamp.FactionName, stamp.SettlementName, stamp.MakerName);
    }

    // A colonist (or any bill worker) finished crafting the item.
    internal static void StampCrafted(Thing thing, Pawn worker)
    {
        var record = Get(thing);
        if (record == null || worker == null) return;
        // Before the text, and apart from it, so whatever Stamp credits cannot change whether the colony made the item.
        record.SetColonyMade(worker.Faction != null && worker.Faction.IsPlayer);
        Stamp(thing, worker.Faction, worker, worker.Faction?.Name, SettlementName(worker.MapHeld), worker.Name?.ToStringFull ?? worker.LabelShort);
    }

    /// <summary>
    /// The name of the place a map belongs to: a settlement's name, otherwise the label of its world object (a camp, site or
    /// space map). Null without a map.
    /// </summary>
    public static string SettlementName(Map map)
    {
        var parent = map?.Parent;
        if (parent == null) return null;
        return parent is Settlement settlement ? PlaceName(settlement) : parent.Label;
    }

    /// <summary>A settlement's own name, or its label when it has none.</summary>
    internal static string PlaceName(Settlement settlement) => settlement.HasName ? settlement.Name : settlement.Label;
}
