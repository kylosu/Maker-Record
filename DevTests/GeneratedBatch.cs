using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using static MakerRecord.DevTests.Fixtures;

namespace MakerRecord.DevTests;

// Ticket 02: weapons and apparel generated on world pawns, and trader stock, carry the maker the generating faction implies.
public sealed class GeneratedBatch : Batch
{
    private const string P = "makerrecord.generated.";
    private const string Canary = P + "canary", Raid = P + "raid-gear", Stock = P + "trader-stock", Above = P + "above-tech",
        Orbital = P + "orbital-stock", Orbital0 = P + "orbital-no-faction", Rng = P + "rng-isolated", Perf = "perf.raid-60-pawns";

    // Measured on the dev machine before this was set: a raid of 60 or more pawns (71 to 81 generated) takes about 30 ms to
    // generate and stamping added 1 to 5 ms across runs. The budget is 25 ms: five times the worst measurement, so timing noise
    // and slower machines pass, and still under the generation cost it rides on. Stamping must never be the part of a raid
    // arriving that a player notices.
    private const double PerfBudgetMs = 25;

    public override string Id => "makerrecord-generated";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the test world has a hostile humanlike faction and a trading faction, each with settlements, and a faction below Industrial"),
        new PlannedCase(Raid, Levels.Mechanical, "every weapon and piece of apparel on a generated raid group shows the raiding faction, a settlement of it and a maker name, and none is colony-made"),
        new PlannedCase(Stock, Levels.Mechanical, "settlement trader stock shows a maker; stock not above the faction's tech level is credited to that faction and the trader's own settlement"),
        new PlannedCase(Above, Levels.Mechanical, "stock above a tribal faction's tech level is credited to a faction at the lowest tech level that could build it, even when a higher-tech faction exists; stock at the tribe's level goes to the tribe"),
        new PlannedCase(Rng, Levels.Mechanical, "stamping a trader's weapon leaves the next random number of a seeded generation unchanged"),
        new PlannedCase(Orbital, Levels.Mechanical, "an orbital trade ship's weapons and apparel show a maker"),
        new PlannedCase(Orbital0, Levels.Mechanical, "a trade ship with no faction credits only a faction that could build the item, or shows maker unknown"),
        new PlannedCase(Perf, Levels.Mechanical, $"generating a raid of 60 pawns with stamping on adds under {PerfBudgetMs} ms"),
    };

    private static List<Thing> GearOf(Pawn pawn)
    {
        var items = new List<Thing>();
        if (pawn.equipment != null) items.AddRange(pawn.equipment.AllEquipmentListForReading);
        if (pawn.apparel != null) items.AddRange(pawn.apparel.WornApparel);
        if (pawn.inventory != null) items.AddRange(pawn.inventory.innerContainer.Where(t => t.def.IsWeapon || t.def.IsApparel));
        return items.Where(t => MakerRecords.Get(t) != null).ToList();
    }

    private static List<Settlement> SettlementsOf(Faction f) => Find.WorldObjects.Settlements.Where(s => s.Faction == f).ToList();

    private static List<Pawn> RaidGroup(Faction f, Map map, float points) => PawnGroupMakerUtility.GeneratePawns(
        new PawnGroupMakerParms { groupKind = PawnGroupKindDefOf.Combat, tile = map.Tile, faction = f, points = points, generateFightersOnly = true, inhabitants = false },
        false).ToList();

    private static void Discard(IEnumerable<Pawn> pawns)
    {
        foreach (var p in pawns.ToList()) Find.WorldPawns.PassToWorld(p, PawnDiscardDecideMode.Discard);
    }

    private static Faction Raider(Map map) => Find.FactionManager.AllFactionsListForReading
        .Where(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer) && SettlementsOf(f).Count > 0)
        .OrderByDescending(f => f.def.techLevel).FirstOrDefault();

    private static Faction Trader() => Find.FactionManager.AllFactionsListForReading
        .Where(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && SettlementsOf(f).Count > 0 && !f.def.caravanTraderKinds.NullOrEmpty())
        .OrderByDescending(f => f.def.techLevel).FirstOrDefault();

    // The quickstart world has only Industrial factions, so a tribe is added for the era cases and removed with the batch's world.
    private static Faction Tribe()
    {
        var existing = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.def.techLevel < TechLevel.Industrial);
        if (existing != null) return existing;
        var tribe = FactionGenerator.NewGeneratedFaction(Find.WorldGrid.Surface, new FactionGeneratorParms(DefDatabase<FactionDef>.GetNamed("TribeRough")));
        Find.FactionManager.Add(tribe);
        return tribe;
    }

    private static Faction FactionNamed(string name) => Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.Name == name);

    private static bool IsWeaponOrApparel(Thing t) => t.def.IsWeapon || t.def.IsApparel;

    private static bool CouldBeBuilt(Thing t, Faction trader) => t.def.techLevel <= trader.def.techLevel
        || Find.FactionManager.AllFactionsListForReading.Any(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.def.techLevel >= t.def.techLevel);

    // A faction above every other tech level, added for the era case and removed after it. Cloned from a tribe's def, which the
    // world generator already handles, with only the tech level and name changed.
    private static Faction UltraFaction()
    {
        var def = (FactionDef)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(DefDatabase<FactionDef>.GetNamed("TribeRough"), null);
        def.defName = "MakerRecordTestUltra";
        def.techLevel = TechLevel.Ultra;
        var faction = FactionGenerator.NewGeneratedFaction(Find.WorldGrid.Surface, new FactionGeneratorParms(def));
        Find.FactionManager.Add(faction);
        return faction;
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        Kit.RemoveStartingColonists(ctx);
        yield return Wait.Ticks(1);
        var map = ctx.Map;
        var raider = Raider(map);
        var trader = Trader();
        var tribe = Tribe();

        {
            var c = ctx.Begin(Canary);
            c.Observe("raider", raider?.Name).Observe("trader", trader?.Name).Observe("tribe", tribe?.Name)
                .Observe("factions", string.Join(", ", Find.FactionManager.AllFactionsListForReading.Select(f => $"{f.def.defName}({f.def.techLevel},{SettlementsOf(f).Count})")));
            c.Step(raider != null, "a hostile humanlike faction with settlements exists");
            c.Step(trader != null, "a trading faction with settlements exists");
            c.Step(tribe != null && tribe.def.techLevel < TechLevel.Industrial, "a faction below Industrial exists");
            c.Conclude();
        }
        if (raider == null || trader == null) yield break;

        {
            var c = ctx.Begin(Raid);
            var group = RaidGroup(raider, map, 2500);
            var items = group.SelectMany(GearOf).ToList();
            var names = SettlementsOf(raider).Select(s => s.Name ?? s.Label).ToHashSet();
            var cards = items.Select(Card).ToList();
            c.Observe("pawns", group.Count).Observe("items", items.Count).Observe("first", cards.Count > 0 ? Describe(cards[0]) : "none");
            c.Step(group.Count > 0 && items.Count > 0, $"the raid group of {group.Count} carries {items.Count} weapons and apparel");
            c.Step(cards.All(k => Line(k, MakerFaction) == raider.Name), $"every item shows {raider.Name} as the maker's faction");
            c.Step(cards.All(k => Line(k, MadeIn) != null && names.Contains(Line(k, MadeIn))), "every item shows a settlement of that faction");
            c.Step(cards.All(k => !string.IsNullOrEmpty(Line(k, MadeBy)) && Line(k, MadeBy) != "unknown"), "every item shows a maker's name");
            c.Step(items.All(t => !MakerRecords.ColonyMade(t)), "no item is flagged colony-made");
            Discard(group);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Stock);
            var settlement = SettlementsOf(trader).First();
            var kinds = trader.def.caravanTraderKinds.Concat(trader.def.visitorTraderKinds ?? new List<TraderKindDef>()).Distinct().ToList();
            var things = new List<Thing>();
            foreach (var kind in kinds)
                things.AddRange(ThingSetMakerDefOf.TraderStock.root.Generate(new ThingSetMakerParams { traderDef = kind, tile = settlement.Tile, makingFaction = trader }));
            var items = things.Where(IsWeaponOrApparel).ToList();
            var cards = items.Select(Card).ToList();
            var inTech = items.Where(t => t.def.techLevel <= trader.def.techLevel).ToList();
            var inTechCards = inTech.Select(Card).ToList();
            c.Observe("kinds", kinds.Count).Observe("items", items.Count).Observe("atOrBelowTech", inTech.Count)
                .Observe("first", cards.Count > 0 ? Describe(cards[0]) : "none");
            c.Step(items.Count > 0, $"the trader's stock holds {items.Count} weapons and apparel");
            c.Step(cards.Where(k => Line(k, MakerFaction) != null).All(k => Line(k, MadeBy) != "unknown"), "every credited item shows a maker's name");
            c.Step(items.All(t => MakerRecords.Get(t).HasRecord == CouldBeBuilt(t, trader)), "every item that some faction could have built is stamped, and any other shows maker unknown");
            c.Step(inTech.Count > 0 && inTechCards.All(k => Line(k, MakerFaction) == trader.Name), $"stock at or below {trader.def.techLevel} is credited to {trader.Name}");
            c.Step(inTechCards.All(k => Line(k, MadeIn) == (settlement.Name ?? settlement.Label)), "and to the trader's own settlement");
            c.Step(items.All(t => !MakerRecords.ColonyMade(t)), "no item is flagged colony-made");
            foreach (var t in things) t.Destroy();
            c.Conclude();
        }

        if (tribe != null)
        {
            var c = ctx.Begin(Above);
            var kind = DefDatabase<TraderKindDef>.AllDefsListForReading.First();
            var club = ThingMaker.MakeThing(Kit.Def("MeleeWeapon_Club"), ThingDefOf.WoodLog);
            var revolver = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            club.PostGeneratedForTrader(kind, map.Tile, tribe);
            revolver.PostGeneratedForTrader(kind, map.Tile, tribe);
            var clubCard = Card(club);
            var revolverCard = Card(revolver);
            var credited = FactionNamed(Line(revolverCard, MakerFaction));
            c.Observe("club", Describe(clubCard)).Observe("revolver", Describe(revolverCard));
            c.Step(club.def.techLevel <= tribe.def.techLevel, $"the club is not above {tribe.Name}'s tech level");
            c.Step(Line(clubCard, MakerFaction) == tribe.Name, $"the club is credited to {tribe.Name}");
            c.Step(revolver.def.techLevel > tribe.def.techLevel, $"the revolver is above {tribe.Name}'s tech level");
            c.Step(credited != null && credited != tribe && credited.def.techLevel >= revolver.def.techLevel,
                $"the revolver is credited to {credited?.Name ?? "no faction"}, which could build it");
            // With an Ultra faction present, an Industrial item must still go to an Industrial one: the closest tech level that could build it.
            var ultra = UltraFaction();
            var draws = new List<Faction>();
            for (int i = 0; i < 40; i++)
            {
                var gun = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
                gun.PostGeneratedForTrader(kind, map.Tile, tribe);
                draws.Add(FactionNamed(Line(Card(gun), MakerFaction)));
            }
            c.Observe("ultra", ultra.Name).Observe("drawn", string.Join(", ", draws.Select(f => f?.def.techLevel.ToString() ?? "none").Distinct()));
            c.Step(draws.All(f => f != null && f.def.techLevel == TechLevel.Industrial), "40 revolvers are all credited to an Industrial faction, never to the Ultra one");
            var rifle = ThingMaker.MakeThing(Kit.Def("Gun_ChargeRifle"));
            rifle.PostGeneratedForTrader(kind, map.Tile, tribe);
            bool anyCanBuild = Find.FactionManager.AllFactionsListForReading.Any(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.def.techLevel >= rifle.def.techLevel);
            var rifleFaction = FactionNamed(Line(Card(rifle), MakerFaction));
            c.Step(anyCanBuild ? rifleFaction != null && rifleFaction.def.techLevel >= rifle.def.techLevel : Line(Card(rifle), Maker) == MakerUnknown,
                $"the charge rifle ({rifle.def.techLevel}) is credited to {rifleFaction?.Name ?? "no one"}, a faction that could build it, or shows maker unknown when none could");
            c.Step(!MakerRecords.ColonyMade(club) && !MakerRecords.ColonyMade(revolver) && !MakerRecords.ColonyMade(rifle), "none is flagged colony-made");
            Find.FactionManager.AllFactionsListForReading.Remove(ultra);
            c.Conclude();
        }

        if (tribe != null)
        {
            // Stamping chooses a settlement and a name at random; it must not shift the seeded random state of the generation it rides on.
            var c = ctx.Begin(Rng);
            var kind = DefDatabase<TraderKindDef>.AllDefsListForReading.First();
            int NextAfterStock(bool withRecord)
            {
                var gun = (ThingWithComps)ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
                if (!withRecord) gun.AllComps.RemoveAll(x => x is CompMakerRecord);
                Rand.PushState(7777);
                try { gun.PostGeneratedForTrader(kind, map.Tile, trader); return Rand.Int; }
                finally { Rand.PopState(); }
            }
            int with = NextAfterStock(true), without = NextAfterStock(false);
            c.Observe("with", with).Observe("without", without);
            c.Step(with == without, "the next random number after stocking a weapon is the same with and without the maker record");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Orbital);
            var kind = DefDatabase<TraderKindDef>.AllDefsListForReading.Where(k => k.orbital).First(k => k.defName.Contains("Combat"));
            var ship = new TradeShip(kind, trader);
            map.passingShipManager.AddShip(ship);
            ship.GenerateThings();
            var items = ship.Goods.Where(IsWeaponOrApparel).ToList();
            var cards = items.Select(Card).ToList();
            c.Observe("kind", kind.defName).Observe("items", items.Count).Observe("first", cards.Count > 0 ? Describe(cards[0]) : "none");
            c.Step(items.Count > 0, $"the ship holds {items.Count} weapons and apparel");
            c.Step(cards.All(k => Line(k, MakerFaction) != null), "every item shows a maker's faction");
            c.Step(items.Where(t => t.def.techLevel <= trader.def.techLevel).Select(Card).All(k => Line(k, MakerFaction) == trader.Name),
                $"items at or below {trader.def.techLevel} are credited to the ship's faction, {trader.Name}");
            foreach (var t in ship.Goods.ToList()) t.Destroy();
            map.passingShipManager.RemoveShip(ship);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Orbital0);
            var kind = DefDatabase<TraderKindDef>.AllDefsListForReading.Where(k => k.orbital).First(k => k.defName.Contains("Combat"));
            var ship = new TradeShip(kind);
            map.passingShipManager.AddShip(ship);
            ship.GenerateThings();
            var items = ship.Goods.Where(IsWeaponOrApparel).ToList();
            var cards = items.Select(Card).ToList();
            c.Observe("items", items.Count).Observe("first", cards.Count > 0 ? Describe(cards[0]) : "none");
            c.Step(items.Count > 0, $"the ship holds {items.Count} weapons and apparel");
            c.Step(items.All(t => MakerRecords.Get(t).HasRecord == (FactionNamed(Line(Card(t), MakerFaction)) != null)),
                "each item shows either a real faction or maker unknown");
            c.Step(items.Where(t => MakerRecords.Get(t).HasRecord).All(t => FactionNamed(Line(Card(t), MakerFaction)).def.techLevel >= t.def.techLevel),
                "every credited faction could build its item");
            foreach (var t in ship.Goods.ToList()) t.Destroy();
            map.passingShipManager.RemoveShip(ship);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Perf);
            var original = AccessTools.Method(typeof(PawnGenerator), "GenerateGearFor", new[] { typeof(Pawn), typeof(PawnGenerationRequest) });
            int pawns = 0;
            void OneRaid()
            {
                var made = new List<Pawn>();
                while (made.Count < 60) made.AddRange(RaidGroup(raider, map, 2500));
                pawns = made.Count;
                Discard(made);
            }
            var cost = PerfTiming.PatchCost(original, OneRaid, calls: 1);
            cost.Report(c, scale: 1, situation: "one raid of 60 or more pawns");
            c.Observe("pawnsPerRaid", pawns);
            c.Expect("addedMs", $"< {PerfBudgetMs}");
            c.Check(cost.AddedMsPerCall < PerfBudgetMs, $"stamping adds {cost.AddedMsPerCall:F2} ms to a raid, over the {PerfBudgetMs} ms budget");
        }
    }
}
