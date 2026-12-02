using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using static MakerRecord.DevTests.Fixtures;

namespace MakerRecord.DevTests;

// Ticket 01: records survive a save and reload, are kept as text so they outlive the crafter, and an unstamped item is still
// "maker unknown" after the load.
public sealed class SavesBatch : Batch
{
    private const string P = "makerrecord.saves.";
    private const string Before = P + "before-save", Reload = P + "reload-keeps-record";

    public override string Id => "makerrecord-saves";
    public override int SegmentCount => 2;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Before, Levels.Mechanical, "a colonist crafts a club and tribalwear, then is discarded; both still name the colonist before the save"),
        new PlannedCase(Reload, Levels.Mechanical, "after save and load the club and tribalwear show the same maker, settlement and faction and are still colony-made; a revolver made in code, and one saved with no record comp at all, still show maker unknown"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        if (index == 0)
        {
            var area = Kit.Area(ctx, 20, 14);
            Kit.RemoveStartingColonists(ctx);
            yield return Wait.Ticks(1);
            var c = ctx.Begin(Before);
            var spot = Kit.Place(ctx, "CraftingSpot", new IntVec3(area.minX + 10, 0, area.minZ + 8));
            var crafter = Kit.Worker(ctx, new IntVec3(area.minX + 4, 0, area.minZ + 3), CraftingSpotWork(), SkillDefOf.Crafting);
            string name = crafter.Name.ToStringFull;
            var club = Craft(ClubRecipe, crafter, spot, ThingDefOf.WoodLog, 100);
            var tribal = Craft(TribalRecipe, crafter, spot, ThingDefOf.Cloth, 100);
            var revolver = ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            GenSpawn.Spawn(club, new IntVec3(area.minX + 6, 0, area.minZ + 10), map);
            GenSpawn.Spawn(tribal, new IntVec3(area.minX + 8, 0, area.minZ + 10), map);
            GenSpawn.Spawn(revolver, new IntVec3(area.minX + 12, 0, area.minZ + 10), map);
            // An item saved before the mod existed has no record comp at all, so nothing is written for it.
            var legacy = (ThingWithComps)ThingMaker.MakeThing(Kit.Def("Gun_Revolver"));
            legacy.AllComps.RemoveAll(x => x is CompMakerRecord);
            GenSpawn.Spawn(legacy, new IntVec3(area.minX + 14, 0, area.minZ + 10), map);
            c.Step(!legacy.AllComps.OfType<CompMakerRecord>().Any(),"the legacy revolver has no maker record comp before the save");
            // The record must not depend on the pawn: the crafter is discarded before the save.
            int crafterId = crafter.thingIDNumber;
            crafter.DeSpawn();
            Find.WorldPawns.PassToWorld(crafter, PawnDiscardDecideMode.Discard);
            c.Note($"{name} crafted a club and tribalwear, then was discarded from the game");
            c.Step(crafter.Discarded, "the crafter is discarded");
            c.Step(Line(Card(club), MadeBy) == name && Line(Card(tribal), MadeBy) == name, $"both items still say made by {name}");
            c.Conclude();
            ctx.Remember("name", name);
            ctx.Remember("crafter", crafterId.ToString());
            ctx.Remember("club", club.thingIDNumber.ToString());
            ctx.Remember("tribal", tribal.thingIDNumber.ToString());
            ctx.Remember("revolver", revolver.thingIDNumber.ToString());
            ctx.Remember("legacy", legacy.thingIDNumber.ToString());
            yield return Wait.Reload();
            yield break;
        }

        yield return Wait.Ticks(1);
        {
            var c = ctx.Begin(Reload);
            string name = ctx.Recall("name");
            var club = ById(map, ctx.Recall("club"));
            var tribal = ById(map, ctx.Recall("tribal"));
            var revolver = ById(map, ctx.Recall("revolver"));
            var legacy = ById(map, ctx.Recall("legacy"));
            if (!Kit.Require(ctx, Reload, (club != null, "the club is on the loaded map"), (tribal != null, "the tribalwear is on the loaded map"),
                    (revolver != null, "the revolver is on the loaded map"), (legacy != null, "the legacy revolver is on the loaded map")))
                yield break;
            bool crafterGone = !Find.WorldPawns.AllPawnsAliveOrDead.Any(p => p.thingIDNumber.ToString() == ctx.Recall("crafter"))
                && !map.mapPawns.AllPawns.Any(p => p.thingIDNumber.ToString() == ctx.Recall("crafter"));
            c.Expect(MadeBy, name).Expect(MadeIn, ColonySettlement).Expect(MakerFaction, ColonyFaction);
            foreach (var item in new[] { club, tribal })
            {
                var card = Card(item);
                c.Observe(item.def.defName, Describe(card));
                c.Step(Line(card, MadeBy) == name && Line(card, MadeIn) == ColonySettlement && Line(card, MakerFaction) == ColonyFaction,
                    $"the loaded {item.LabelNoCount} still says made by {name} in {ColonySettlement}, {ColonyFaction}");
                c.Step(MakerRecords.ColonyMade(item), $"the loaded {item.LabelNoCount} is still colony-made");
            }
            c.Step(crafterGone, "the crafter is not in the loaded game");
            var revolverCard = Card(revolver);
            c.Observe("revolver", Describe(revolverCard));
            c.Step(Line(revolverCard, Maker) == MakerUnknown && !revolverCard.ContainsKey(MadeBy), "the loaded revolver still shows maker unknown");
            c.Step(!MakerRecords.ColonyMade(revolver), "and is not colony-made");
            var legacyCard = Card(legacy);
            c.Observe("legacy", Describe(legacyCard));
            c.Step(MakerRecords.Get(legacy) != null, "the loaded legacy revolver, saved without a record comp, has one now");
            c.Step(Line(legacyCard, Maker) == MakerUnknown && !legacyCard.ContainsKey(MadeBy), "and shows maker unknown");
            c.Step(!MakerRecords.ColonyMade(legacy), "and is not colony-made");
            c.Conclude();
        }
    }
}
