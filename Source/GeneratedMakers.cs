using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakerRecord;

/// <summary>
/// Credits weapons and apparel the game generates rather than a colonist crafts: the gear of generated pawns, and trader stock.
/// Each item is stamped, through <see cref="MakerRecords.Stamp"/>, with a faction, a settlement of it and a made-up maker name.
/// Nothing here sets the colony-made flag.
/// </summary>
[StaticConstructorOnStartup]
public static class GeneratedMakers
{
    static GeneratedMakers()
    {
        var harmony = new Harmony("kylemhb.makerrecord");
        // Class by class, so a patch class added elsewhere is never applied twice.
        harmony.CreateClassProcessor(typeof(GenerateGearPatch)).Patch();
        harmony.CreateClassProcessor(typeof(TradeShipPatch)).Patch();
    }

    // The one place generated items are written, the faction-aware overload is called only here.
    private static void Write(Thing item, Faction faction, string settlementName, string makerName) =>
        MakerRecords.Stamp(item, faction, null, faction?.Name, settlementName, makerName);

    /// <summary>Stamps the weapons, apparel and carried weapons and apparel of a pawn that was just given its starting gear.</summary>
    internal static void StampPawnGear(Pawn pawn)
    {
        var faction = pawn.Faction;
        // The player's starting colonists have no maker to credit; their gear stays "maker unknown".
        if (faction == null || faction.IsPlayer) return;
        var settlements = SettlementsOf(faction);
        if (pawn.equipment != null)
            foreach (var item in pawn.equipment.AllEquipmentListForReading) StampFrom(item, faction, settlements);
        if (pawn.apparel != null)
            foreach (var item in pawn.apparel.WornApparel) StampFrom(item, faction, settlements);
        if (pawn.inventory != null)
            foreach (var item in pawn.inventory.innerContainer)
                if (item.def.IsWeapon || item.def.IsApparel) StampFrom(item, faction, settlements);
    }

    /// <summary>
    /// Stamps one item of trader stock. <paramref name="stockFaction"/> is the faction the stock was made for; null (an orbital
    /// ship, whose hook passes none) is handled by <see cref="StampTradeShip"/> instead. Stock above the faction's tech level
    /// is credited to a faction that could have built it.
    /// </summary>
    internal static void StampStock(Thing item, PlanetTile tile, Faction stockFaction)
    {
        if (stockFaction == null || stockFaction.IsPlayer) return;
        var maker = CreditedFaction(item.def, stockFaction);
        if (maker == null) return; // no faction could have built it: the record stays empty, "maker unknown"
        // A settlement trader's stock is made in the trader's own settlement.
        var home = Find.WorldObjects.SettlementAt(tile);
        var settlements = home != null && home.Faction == maker ? new List<Settlement> { home } : SettlementsOf(maker);
        StampFrom(item, maker, settlements);
    }

    /// <summary>Stamps the stock of an orbital trade ship that the comp hook left alone because the game passes no faction there.</summary>
    internal static void StampTradeShip(TradeShip ship)
    {
        foreach (var item in ship.Goods)
        {
            var record = MakerRecords.Get(item);
            if (record == null || record.HasRecord) continue;
            var maker = CreditedFaction(item.def, ship.Faction);
            if (maker == null) continue;
            StampFrom(item, maker, SettlementsOf(maker));
        }
    }

    /// <summary>
    /// The faction credited with an item of a trader's stock: the trader's faction, unless the item is above its tech level,
    /// then a random non-player faction whose tech level reaches the item's. Null when none does.
    /// </summary>
    public static Faction CreditedFaction(ThingDef def, Faction trader)
    {
        if (trader != null && !trader.IsPlayer && (def.techLevel == TechLevel.Undefined || def.techLevel <= trader.def.techLevel)) return trader;
        var capable = new List<Faction>();
        foreach (var f in Find.FactionManager.AllFactionsListForReading)
            if (!f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.def.techLevel >= def.techLevel) capable.Add(f);
        return capable.Count == 0 ? null : capable.RandomElement();
    }

    private static void StampFrom(Thing item, Faction faction, List<Settlement> settlements)
    {
        if (MakerRecords.Get(item) == null) return;
        var settlement = settlements.Count == 0 ? null : settlements.RandomElement();
        Write(item, faction, settlement == null ? null : (settlement.HasName ? settlement.Name : settlement.Label), MakerNameFor(faction));
    }

    private static List<Settlement> SettlementsOf(Faction faction)
    {
        var all = Find.WorldObjects.Settlements;
        var result = new List<Settlement>();
        for (int i = 0; i < all.Count; i++)
            if (all[i].Faction == faction) result.Add(all[i]);
        return result;
    }

    // A plausible name from the faction's own name maker, not a generated pawn: it is the same cost for every item. Factions
    // without a culture or name maker of their own (the base game's outlanders) use the standard human name lists.
    private static string MakerNameFor(Faction faction)
    {
        var gender = Rand.Bool ? Gender.Male : Gender.Female;
        var rules = (faction.ideos?.PrimaryCulture ?? faction.def.allowedCultures?.RandomElementWithFallback())?.GetPawnNameMaker(gender)
            ?? faction.def.basicMemberKind?.GetNameMaker(gender);
        if (rules != null) return NameGenerator.GenerateName(rules, System.Array.Empty<string>(), false, null);
        // Most base-game cultures have no name rules and take their pawns' names from the standard name lists.
        var bank = PawnNameDatabaseShuffled.BankOf(PawnNameCategory.HumanStandard);
        return bank.GetName(PawnNameSlot.First, gender, false) + " " + bank.GetName(PawnNameSlot.Last, Gender.None, false);
    }
}

[HarmonyPatch(typeof(PawnGenerator), "GenerateGearFor", new[] { typeof(Pawn), typeof(PawnGenerationRequest) })]
internal static class GenerateGearPatch
{
    // The faction is already set here, and the postfix covers new pawns and redressed world pawns alike.
    private static void Postfix(Pawn pawn) => GeneratedMakers.StampPawnGear(pawn);
}

[HarmonyPatch(typeof(TradeShip), nameof(TradeShip.GenerateThings))]
internal static class TradeShipPatch
{
    private static void Postfix(TradeShip __instance) => GeneratedMakers.StampTradeShip(__instance);
}
