using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakerRecord.DevTests.Fixtures;

namespace MakerRecord.DevTests;

// Ticket 03: a dependent mod can change who an item credits, and can ask whether the colony made it.
public sealed class HookBatch : Batch
{
    private const string P = "makerrecord.hook.";
    private const string Canary = P + "canary", Override = P + "override", Order = P + "order", Colony = "makerrecord.colony.";
    private const string Made = Colony + "made-crafted", Generated = Colony + "not-generated", Looted = Colony + "not-looted",
        Bought = Colony + "not-bought", Independent = Colony + "independent-of-override";

    public override string Id => "makerrecord-hook";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "a hostile faction with weapon-carrying pawns, a combat trader, and the crafting spot exist"),
        new PlannedCase(Override, Levels.PlayerWorkflow, "a test override credits a master: the club a colonist crafts shows the master, the master's settlement and faction on its info card, and the override received the item, faction and crafter"),
        new PlannedCase(Order, Levels.Mechanical, "overrides run by priority then registration order, each seeing the earlier one's changes; an unregistered override stops applying"),
        new PlannedCase(Made, Levels.Mechanical, "the colony-made check is true for a colonist's crafted club and tribalwear"),
        new PlannedCase(Generated, Levels.Mechanical, "false for the weapon and apparel a generated non-colony pawn wears"),
        new PlannedCase(Looted, Levels.Mechanical, "false for gear taken off a non-colony pawn and carried by a colonist"),
        new PlannedCase(Bought, Levels.Mechanical, "false for weapons and apparel from a trader's generated stock after the colony buys them and they arrive on its map"),
        new PlannedCase(Independent, Levels.Mechanical, "a colony craft stays colony-made when an override blanks every name, and foreign gear stays not-colony-made when an override credits the colony"),
    };

    private sealed class Seen { public Thing Thing; public Faction Faction; public Pawn Crafter; }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var area = Kit.Area(ctx, 20, 14);
        Kit.RemoveStartingColonists(ctx);
        yield return Wait.Ticks(1);
        var map = ctx.Map;

        var hostile = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer));
        var traderDef = DefDatabase<TraderKindDef>.GetNamedSilentFail("Orbital_CombatSupplier");
        var spot = Kit.Place(ctx, "CraftingSpot", new IntVec3(area.minX + 10, 0, area.minZ + 8));
        var crafter = Kit.Worker(ctx, new IntVec3(area.minX + 4, 0, area.minZ + 3), CraftingSpotWork(), SkillDefOf.Crafting);
        string crafterName = crafter.Name.ToStringFull;

        {
            var c = ctx.Begin(Canary);
            c.Observe("hostile", hostile?.Name).Observe("trader", traderDef?.defName);
            c.Step(hostile != null, "the test world has a hostile humanlike faction");
            c.Step(traderDef != null, "the Orbital_CombatSupplier trader kind exists");
            c.Step(spot != null && crafter.Spawned, "the crafting spot and the crafter are placed");
            c.Conclude();
        }
        if (hostile == null || traderDef == null) yield break;

        const string Master = "Test Master", MasterSite = "Master's Forge", MasterFaction = "Test Masters";

        // The override case: crafted through the real bill job, credited to a master.
        var seen = new List<Seen>();
        MakerOverride credit = s =>
        {
            seen.Add(new Seen { Thing = s.Thing, Faction = s.Faction, Crafter = s.Crafter });
            s.MakerName = Master; s.SettlementName = MasterSite; s.FactionName = MasterFaction;
        };
        MakerRecords.RegisterOverride(credit);
        Thing club = null;
        {
            var c = ctx.Begin(Override);
            c.Subject(crafter);
            var clubDef = Kit.Def("MeleeWeapon_Club");
            var before = AllOf(map, clubDef).Select(t => t.thingIDNumber).ToHashSet();
            var wood = ThingMaker.MakeThing(ThingDefOf.WoodLog);
            wood.stackCount = 150;
            GenPlace.TryPlaceThing(wood, new IntVec3(area.minX + 10, 0, area.minZ + 4), map, ThingPlaceMode.Near);
            var bill = (Bill_Production)DefDatabase<RecipeDef>.GetNamed(ClubRecipe).MakeNewBill();
            ((IBillGiver)spot).BillStack.AddBill(bill);
            var done = Wait.Until(() => AllOf(map, clubDef).Any(t => !before.Contains(t.thingIDNumber)), 30000, Kit.KeepRested(crafter));
            yield return done;
            bill.suspended = true;
            club = AllOf(map, clubDef).FirstOrDefault(t => !before.Contains(t.thingIDNumber));
            if (done.TimedOut || club == null)
                c.WorkflowInconclusive("no club was made in 30000 ticks", (crafter.Spawned && !crafter.Dead, "the crafter is alive"));
            else
            {
                var card = Card(club);
                c.Expect(MadeBy, Master).Expect(MadeIn, MasterSite).Expect(MakerFaction, MasterFaction).Observe("card", Describe(card));
                c.Step(Line(card, MadeBy) == Master, $"the club's info card says it was made by {Master}, not the colonist");
                c.Step(Line(card, MadeIn) == MasterSite, $"made in {MasterSite}");
                c.Step(Line(card, MakerFaction) == MasterFaction, $"by a member of {MasterFaction}");
                var hit = seen.FirstOrDefault(x => x.Thing == club);
                c.Step(hit != null && hit.Crafter == crafter && hit.Faction == Faction.OfPlayer, "the override received the club, the colonist who crafted it and the colony's faction");
                c.Conclude();
            }
        }
        MakerRecords.UnregisterOverride(credit);

        // Ordering: ascending priority, ties in registration order; later handlers see earlier edits.
        {
            var c = ctx.Begin(Order);
            var log = new List<string>();
            MakerOverride late = s => { log.Add("late:" + s.MakerName); s.MakerName += "+late"; };
            MakerOverride early = s => { log.Add("early:" + s.MakerName); s.MakerName += "+early"; };
            MakerOverride tie = s => { log.Add("tie:" + s.MakerName); s.MakerName += "+tie"; };
            MakerRecords.RegisterOverride(late, 10);
            MakerRecords.RegisterOverride(early, -5);
            MakerRecords.RegisterOverride(tie, 10);
            var item = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            MakerRecords.Stamp(item, "F", "S", "base");
            string stamped = MakerRecords.Get(item).MakerName;
            MakerRecords.UnregisterOverride(late); MakerRecords.UnregisterOverride(early); MakerRecords.UnregisterOverride(tie);
            c.Expect("maker", "base+early+late+tie").Observe("maker", stamped).Observe("log", string.Join(",", log));
            c.Step(stamped == "base+early+late+tie", "priority -5 ran first, then priority 10 in registration order, each seeing the last one's text");
            var item2 = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            MakerRecords.Stamp(item2, "F", "S", "plain");
            c.Step(MakerRecords.Get(item2).MakerName == "plain", "after unregistering, a stamp is written as given");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Made);
            var tribal = Craft(TribalRecipe, crafter, spot, ThingDefOf.Cloth, 100);
            c.Subject(crafter);
            c.Step(club != null && MakerRecords.ColonyMade(club), "the club the colonist crafted is colony-made");
            c.Step(tribal.def.IsApparel && MakerRecords.ColonyMade(tribal), "the tribalwear the colonist crafted is colony-made");
            c.Conclude();
        }

        // Generated gear and looted gear.
        var wearer = GearedPawn(hostile, map);
        var gear = wearer == null ? new List<Thing>() : GearOf(wearer);
        {
            var c = ctx.Begin(Generated);
            c.Observe("pawn", wearer?.LabelShort).Observe("gear", string.Join(", ", gear.Select(t => t.def.defName)));
            c.Step(gear.Count > 0, "a generated pawn of a hostile faction carries a weapon or apparel");
            c.Step(gear.All(t => MakerRecords.Get(t) != null), "each piece carries the maker record");
            c.Step(gear.All(t => !MakerRecords.ColonyMade(t)), "none of it is colony-made");
            c.Conclude();
        }
        {
            var c = ctx.Begin(Looted);
            var taken = new List<Thing>();
            foreach (var t in gear)
            {
                if (t is Apparel a && wearer.apparel.WornApparel.Contains(a)) wearer.apparel.Remove(a);
                else if (t is ThingWithComps w && wearer.equipment.AllEquipmentListForReading.Contains(w)) wearer.equipment.Remove(w);
                else continue;
                if (crafter.inventory.innerContainer.TryAdd(t)) taken.Add(t);
            }
            c.Observe("looted", string.Join(", ", taken.Select(t => t.def.defName)));
            c.Step(taken.Count > 0 && taken.All(t => crafter.inventory.innerContainer.Contains(t)), "a colonist carries gear taken off the non-colony pawn");
            c.Step(taken.All(t => !MakerRecords.ColonyMade(t)), "none of the looted gear is colony-made");
            c.Conclude();
        }

        // Trader stock.
        var stock = new List<Thing>();
        {
            var c = ctx.Begin(Bought);
            var parms = new ThingSetMakerParams { traderDef = traderDef, tile = map.Tile, makingFaction = hostile };
            for (int i = 0; i < 3; i++) stock.AddRange(ThingSetMakerDefOf.TraderStock.root.Generate(parms));
            var items = stock.Where(t => MakerRecords.Get(t) != null).ToList();
            c.Observe("stock", stock.Count.ToString()).Observe("makeable", items.Count.ToString());
            c.Step(items.Count > 0, "the combat trader's stock includes weapons or apparel");
            // Buy it the way vanilla does: PreTraded hands the item to the colony, then it arrives on the map.
            var seller = Find.WorldObjects.Settlements.FirstOrDefault(s => s.Faction == hostile) ?? Find.WorldObjects.Settlements.First(s => s.Faction != Faction.OfPlayer);
            foreach (var t in items)
            {
                t.PreTraded(TradeAction.PlayerBuys, crafter, seller);
                GenPlace.TryPlaceThing(t, new IntVec3(area.minX + 16, 0, area.minZ + 10), map, ThingPlaceMode.Near);
            }
            c.Step(items.All(t => t.Spawned && t.Map == map), "every weapon and piece of apparel bought is on the colony's map");
            c.Step(items.All(t => !MakerRecords.ColonyMade(t)), "none of the bought items is colony-made");
            c.Conclude();
        }

        // The flag does not follow the stamped text.
        {
            var c = ctx.Begin(Independent);
            MakerOverride blank = s => { s.FactionName = null; s.SettlementName = null; s.MakerName = null; };
            MakerOverride colony = s => { s.FactionName = Faction.OfPlayer.Name; s.SettlementName = ColonySettlement; s.MakerName = crafterName; };
            MakerRecords.RegisterOverride(blank);
            var crafted = Craft(TribalRecipe, crafter, spot, ThingDefOf.Cloth, 100);
            MakerRecords.UnregisterOverride(blank);
            c.Step(!MakerRecords.Get(crafted).HasRecord, "an override that blanks every name did blank the colony's craft");
            c.Step(MakerRecords.ColonyMade(crafted), "and the craft is still colony-made");
            MakerRecords.RegisterOverride(colony);
            var foreign = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            MakerRecords.Stamp(foreign, hostile, null, hostile.Name, "Elsewhere", "Foreign Smith");
            MakerRecords.UnregisterOverride(colony);
            c.Step(MakerRecords.Get(foreign).MakerName == crafterName && MakerRecords.Get(foreign).FactionName == Faction.OfPlayer.Name, "an override that credits the colony's crafter and faction did rewrite the foreign item's text");
            c.Step(!MakerRecords.ColonyMade(foreign), "and the item is still not colony-made");
            c.Conclude();
        }

        foreach (var t in stock) t.Destroy();
        wearer?.Destroy();
    }

    private static Pawn GearedPawn(Faction faction, Map map)
    {
        for (int i = 0; i < 12; i++)
        {
            var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(faction.RandomPawnKind(), faction, PawnGenerationContext.NonPlayer, map.Tile, forceGenerateNewPawn: true));
            if (GearOf(pawn).Count > 0) return pawn;
            pawn.Destroy();
        }
        return null;
    }

    private static List<Thing> GearOf(Pawn pawn)
    {
        var gear = new List<Thing>();
        if (pawn.equipment != null) gear.AddRange(pawn.equipment.AllEquipmentListForReading);
        if (pawn.apparel != null) gear.AddRange(pawn.apparel.WornApparel.Cast<Thing>());
        return gear;
    }
}
