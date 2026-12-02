using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakerRecord;

/// <summary>
/// Who made a weapon or piece of apparel. Added to every weapon and apparel def at startup (<see cref="MakerRecords"/>).
/// The maker is kept as text, so the record outlives the pawn and the faction. An item that was never stamped, such as one
/// made before the mod was added, has an empty record and shows "maker unknown".
/// </summary>
public class CompMakerRecord : ThingComp
{
    private string factionName;
    private string settlementName;
    private string makerName;
    // Set only where a colonist crafts the item, apart from the text: a mod that changes the credited maker must not change it.
    private bool colonyMade;

    public string FactionName => factionName;
    public string SettlementName => settlementName;
    public string MakerName => makerName;
    public bool ColonyMade => colonyMade;
    public bool HasRecord => factionName != null || settlementName != null || makerName != null;

    // Only MakerRecords.Stamp writes the text, so every stamping path goes through one place.
    internal void SetText(string faction, string settlement, string maker)
    {
        factionName = faction;
        settlementName = settlement;
        makerName = maker;
    }

    internal void SetColonyMade(bool value) => colonyMade = value;

    public override void Notify_RecipeProduced(Pawn worker)
    {
        base.Notify_RecipeProduced(worker);
        MakerRecords.StampCrafted(parent, worker);
    }

    // Stock a settlement, caravan or visiting trader was generated with. Orbital ships pass no faction and are stamped by a
    // patch on TradeShip.GenerateThings instead.
    public override void PostPostGeneratedForTrader(TraderKindDef trader, PlanetTile forTile, Faction forFaction)
    {
        base.PostPostGeneratedForTrader(trader, forTile, forFaction);
        GeneratedMakers.StampStock(parent, forTile, forFaction);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref factionName, "makerFaction");
        Scribe_Values.Look(ref settlementName, "makerSettlement");
        Scribe_Values.Look(ref makerName, "makerName");
        Scribe_Values.Look(ref colonyMade, "colonyMade");
    }

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        // No base entries: ThingComp's base returns null.
        if (!HasRecord)
        {
            yield return Entry("MakerRecord_Maker", "MakerRecord_MakerUnknown".Translate(), "MakerRecord_MakerUnknownDesc", 0);
            yield break;
        }
        string unknown = "MakerRecord_Unknown".Translate();
        yield return Entry("MakerRecord_MadeBy", makerName ?? unknown, "MakerRecord_MadeByDesc", 2);
        yield return Entry("MakerRecord_MadeIn", settlementName ?? unknown, "MakerRecord_MadeInDesc", 1);
        yield return Entry("MakerRecord_MakerFaction", factionName ?? unknown, "MakerRecord_MakerFactionDesc", 0);
    }

    private static StatDrawEntry Entry(string labelKey, string value, string descKey, int order) =>
        new StatDrawEntry(StatCategoryDefOf.Basics, labelKey.Translate(), value, descKey.Translate(), 4900 + order);
}
