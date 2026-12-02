using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using static MakerRecord.DevTests.Fixtures;

namespace MakerRecord.DevTests;

// Ticket 01: a colonist's crafted weapon and apparel show their maker on the info card; an unstamped item shows "maker unknown".
public sealed class StampingBatch : Batch
{
    private const string P = "makerrecord.stamp.";
    private const string Canary = P + "canary", Weapon = P + "crafted-weapon", Apparel = P + "crafted-apparel", Unknown = P + "maker-unknown";

    public override string Id => "makerrecord-stamping";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "weapon and apparel defs carry the maker record, steel does not; the club and tribalwear recipes exist; the colony's faction and settlement have the runner's names"),
        new PlannedCase(Weapon, Levels.PlayerWorkflow, "a colonist crafts a club at a crafting spot; its info card shows Made by (the colonist), Made in (the colony's settlement) and Maker's faction (the colony)"),
        new PlannedCase(Apparel, Levels.Mechanical, "tribalwear from vanilla's product step shows the same three lines for its crafter"),
        new PlannedCase(Unknown, Levels.Mechanical, "a revolver made in code without a crafter shows Maker: maker unknown and no Made by line"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var area = Kit.Area(ctx, 20, 14);
        Kit.RemoveStartingColonists(ctx);
        yield return Wait.Ticks(1);
        var map = ctx.Map;

        {
            var c = ctx.Begin(Canary);
            var weapons = new[] { "MeleeWeapon_Club", "Gun_Revolver" }.Select(Kit.Def).ToList();
            var apparel = new[] { "Apparel_TribalA", "Apparel_Parka" }.Select(Kit.Def).ToList();
            bool HasComp(ThingDef d) => d.comps.Any(p => p.compClass == typeof(CompMakerRecord));
            string settlement = (map.Parent as Settlement)?.Name;
            c.Observe("faction", Faction.OfPlayer.Name).Observe("settlement", settlement);
            c.Step(weapons.All(HasComp) && apparel.All(HasComp), "the club, revolver, tribalwear and parka defs carry the maker record");
            c.Step(!HasComp(ThingDefOf.Steel), "steel does not");
            c.Step(DefDatabase<RecipeDef>.GetNamedSilentFail(ClubRecipe) != null && DefDatabase<RecipeDef>.GetNamedSilentFail(TribalRecipe) != null,
                "the club and tribalwear recipes exist");
            c.Step(Faction.OfPlayer.Name == ColonyFaction, $"the colony's faction is named {ColonyFaction}");
            c.Step(settlement == ColonySettlement, $"the home map's settlement is named {ColonySettlement}");
            c.Conclude();
        }

        var spot = Kit.Place(ctx, "CraftingSpot", new IntVec3(area.minX + 10, 0, area.minZ + 8));
        var crafter = Kit.Worker(ctx, new IntVec3(area.minX + 4, 0, area.minZ + 3), CraftingSpotWork(), SkillDefOf.Crafting);
        string crafterName = crafter.Name.ToStringFull;

        {
            var c = ctx.Begin(Weapon);
            c.Subject(crafter);
            var club = Kit.Def("MeleeWeapon_Club");
            var before = AllOf(map, club).Select(t => t.thingIDNumber).ToHashSet();
            var wood = ThingMaker.MakeThing(ThingDefOf.WoodLog);
            wood.stackCount = 150;
            GenPlace.TryPlaceThing(wood, new IntVec3(area.minX + 10, 0, area.minZ + 4), map, ThingPlaceMode.Near);
            var bill = (Bill_Production)DefDatabase<RecipeDef>.GetNamed(ClubRecipe).MakeNewBill();
            ((IBillGiver)spot).BillStack.AddBill(bill);
            c.Note($"{crafter.LabelShort} has one bill for a club at a crafting spot, with 150 wood beside it");
            var done = Wait.Until(() => AllOf(map, club).Any(t => !before.Contains(t.thingIDNumber)), 30000, Kit.KeepRested(crafter));
            yield return done;
            bill.suspended = true;
            var made = AllOf(map, club).FirstOrDefault(t => !before.Contains(t.thingIDNumber));
            if (done.TimedOut || made == null)
                c.WorkflowInconclusive("no club was made in 30000 ticks", (crafter.Spawned && !crafter.Dead, "the crafter is alive"),
                    (((IBillGiver)spot).CurrentlyUsableForBills(), "the crafting spot is usable"));
            else
            {
                var card = Card(made);
                c.Expect(MadeBy, crafterName).Expect(MadeIn, ColonySettlement).Expect(MakerFaction, ColonyFaction).Observe("card", Describe(card));
                c.Step(Line(card, MadeBy) == crafterName, $"the club's info card says it was made by {crafterName}");
                c.Step(Line(card, MadeIn) == ColonySettlement, $"made in {ColonySettlement}");
                c.Step(Line(card, MakerFaction) == ColonyFaction, $"by a member of {ColonyFaction}");
                c.Step(!card.ContainsKey(Maker), "and it does not say maker unknown");
                c.Conclude();
            }
        }

        {
            var c = ctx.Begin(Apparel);
            c.Subject(crafter);
            var tribal = Craft(TribalRecipe, crafter, spot, ThingDefOf.Cloth, 100);
            var card = Card(tribal);
            c.Expect(MadeBy, crafterName).Expect(MadeIn, ColonySettlement).Expect(MakerFaction, ColonyFaction).Observe("card", Describe(card));
            c.Step(tribal.def.IsApparel, $"vanilla's product step made apparel ({tribal.def.defName})");
            c.Step(Line(card, MadeBy) == crafterName, $"the tribalwear's info card says it was made by {crafterName}");
            c.Step(Line(card, MadeIn) == ColonySettlement, $"made in {ColonySettlement}");
            c.Step(Line(card, MakerFaction) == ColonyFaction, $"by a member of {ColonyFaction}");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Unknown);
            var revolver = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            var card = Card(revolver);
            c.Observe("card", Describe(card));
            c.Step(MakerRecords.Get(revolver) != null, "the revolver carries the maker record");
            c.Step(Line(card, Maker) == MakerUnknown, "its info card says Maker: maker unknown");
            c.Step(!card.ContainsKey(MadeBy) && !card.ContainsKey(MadeIn) && !card.ContainsKey(MakerFaction), "and shows no Made by, Made in or Maker's faction line");
            c.Conclude();
        }
    }
}
