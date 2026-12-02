using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakerRecord.DevTests;

// Shared setup and readers for the cases. Expected values are English literals from the Keyed file and the runner's colony
// name, so a case run in another language fails on purpose.
public static class Fixtures
{
    public const string ColonyFaction = "Maker Record Test Colony";
    public const string ColonySettlement = "Maker Record Test Colony Site";
    public const string MadeBy = "Made by", MadeIn = "Made in", MakerFaction = "Maker's faction", Maker = "Maker", MakerUnknown = "maker unknown";

    public const string ClubRecipe = "Make_MeleeWeapon_Club", TribalRecipe = "Make_Apparel_TribalA";

    /// <summary>The item's info card lines from comps and the thing itself, label to value.</summary>
    public static Dictionary<string, string> Card(Thing thing)
    {
        var lines = new Dictionary<string, string>();
        foreach (var entry in thing.SpecialDisplayStats())
            lines[entry.LabelCap.ToString()] = entry.ValueString;
        return lines;
    }

    public static string Line(Dictionary<string, string> card, string label) => card.TryGetValue(label, out var v) ? v : null;

    public static string Describe(Dictionary<string, string> card) =>
        string.Join("; ", new[] { MadeBy, MadeIn, MakerFaction, Maker }.Where(card.ContainsKey).Select(k => k + ": " + card[k]));

    // The work type that takes bills at a crafting spot, read from the work giver rather than assumed.
    public static WorkTypeDef CraftingSpotWork() =>
        DefDatabase<WorkGiverDef>.AllDefsListForReading.First(w => w.fixedBillGiverDefs != null && w.fixedBillGiverDefs.Any(d => d.defName == "CraftingSpot")).workType;

    /// <summary>Runs vanilla's product step for a recipe as if <paramref name="worker"/> finished the bill.</summary>
    public static Thing Craft(string recipe, Pawn worker, Thing billGiver, ThingDef stuff, int stuffCount)
    {
        var ingredient = ThingMaker.MakeThing(stuff);
        ingredient.stackCount = stuffCount;
        var products = GenRecipe.MakeRecipeProducts(DefDatabase<RecipeDef>.GetNamed(recipe), worker, new List<Thing> { ingredient }, ingredient,
            (IBillGiver)billGiver, null, null, null).ToList();
        return products.Single();
    }

    /// <summary>Every thing of a def on the map, carried and held ones included.</summary>
    public static List<Thing> AllOf(Map map, ThingDef def)
    {
        var all = new List<Thing>();
        ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForDef(def), all);
        return all.Distinct().ToList();
    }

    public static Thing ById(Map map, string id) =>
        int.TryParse(id, out int n) ? map.listerThings.AllThings.FirstOrDefault(t => t.thingIDNumber == n) : null;
}
