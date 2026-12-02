using System.Collections.Generic;
using System.Linq;
using RimWorldDevTests;
using Verse;

namespace MakerRecord.DevTests;

// Startup errors. The runner counts errors only from the first batch on; this batch reads the game's whole in-memory log.
public sealed class StartupBatch : Batch
{
    private const string Clean = "makerrecord.startup.startup-log-clean";

    public override string Id => "makerrecord-startup";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Clean, Levels.Mechanical, "the log from startup to this batch holds no error naming the mod or its namespace, and the mod logged that it added its comp"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var c = ctx.Begin(Clean);
        var errors = Log.Messages.Where(m => (m.type == LogMessageType.Error || m.type == LogMessageType.Warning)
            && ((m.text ?? "").Contains("Maker Record") || (m.text ?? "").Contains("MakerRecord") || (m.StackTrace ?? "").Contains("MakerRecord")))
            .Where(m => !(m.text ?? "").Contains("[Maker Record tests]")).ToList();
        bool added = Log.Messages.Any(m => (m.text ?? "").StartsWith("[Maker Record] Added the maker record to"));
        // The game keeps the newest 1000 messages and drops the oldest, so a full queue may no longer hold startup.
        int kept = Log.Messages.Count();
        c.Observe("errorsAndWarnings", errors.Count).Observe("messagesKept", kept);
        foreach (var e in errors.Take(3)) c.Note("logged: " + e.text.Split('\n')[0]);
        if (kept >= 1000)
            c.NotApplicable("the game's log is full (1000 messages), so startup may have been dropped; run this batch first in a fresh launch");
        else
        {
            c.Step(added, "the mod logged that it added the maker record to weapon and apparel defs");
            c.Step(errors.Count == 0, "no error or warning naming the mod was logged at startup");
            c.Conclude();
        }
    }
}
