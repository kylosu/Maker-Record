using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MakerRecord;

/// <summary>
/// What an override sees and may change when an item is stamped. Set <see cref="FactionName"/>, <see cref="SettlementName"/>
/// and <see cref="MakerName"/>; null means "unknown" and shows as such on the info card.
/// </summary>
public sealed class MakerStamp
{
    /// <summary>The item being stamped.</summary>
    public Thing Thing { get; }

    /// <summary>The maker's faction where the stamping path knows it, otherwise null. Not saved with the item.</summary>
    public Faction Faction { get; }

    /// <summary>The pawn who crafted the item, or null when it was not crafted by a pawn. Not saved with the item.</summary>
    public Pawn Crafter { get; }

    public string FactionName { get; set; }
    public string SettlementName { get; set; }
    public string MakerName { get; set; }

    internal MakerStamp(Thing thing, Faction faction, Pawn crafter, string factionName, string settlementName, string makerName)
    {
        Thing = thing;
        Faction = faction;
        Crafter = crafter;
        FactionName = factionName;
        SettlementName = settlementName;
        MakerName = makerName;
    }
}

/// <summary>
/// Changes the credited maker while an item is stamped. Edit the stamp's names in place. The change applies only to the stored
/// text: whether the colony made the item (<see cref="MakerRecords.ColonyMade"/>) is not affected.
/// </summary>
public delegate void MakerOverride(MakerStamp stamp);

public static partial class MakerRecords
{
    private struct Registered
    {
        public MakerOverride Override;
        public int Priority;
    }

    private static readonly List<Registered> overrides = new List<Registered>();

    /// <summary>
    /// Adds an override that runs on every stamp. Overrides run in ascending <paramref name="priority"/>; overrides with the
    /// same priority run in the order they were registered. Each one sees the names the earlier ones left, so the last to run
    /// has the final say. Register once at startup, for example from a <c>[StaticConstructorOnStartup]</c> class.
    /// </summary>
    public static void RegisterOverride(MakerOverride handler, int priority = 0)
    {
        if (handler == null) throw new ArgumentNullException(nameof(handler));
        int at = overrides.Count;
        while (at > 0 && overrides[at - 1].Priority > priority) at--;
        overrides.Insert(at, new Registered { Override = handler, Priority = priority });
    }

    /// <summary>Removes a registered override. Does nothing when it is not registered.</summary>
    public static void UnregisterOverride(MakerOverride handler)
    {
        int at = overrides.FindIndex(r => r.Override == handler);
        if (at >= 0) overrides.RemoveAt(at);
    }

    private static void ApplyOverrides(MakerStamp stamp)
    {
        // Iterate a copy so an override may register or remove overrides. One mod's exception must not stop the stamp.
        foreach (var r in overrides.ToArray())
        {
            try { r.Override(stamp); }
            catch (Exception e) { Log.Error($"[Maker Record] A maker override threw an exception: {e}"); } // not translated
        }
    }
}
