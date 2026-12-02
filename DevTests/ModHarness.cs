using System;
using System.Collections.Generic;
using RimWorldDevTests;

namespace MakerRecord.DevTests;

public sealed class ModHarness : HarnessSettings
{
    public override string DisplayName => "Maker Record";
    public override string ArgPrefix => "makerrecord";
    public override string PackageId => "kylemhb.makerrecord";
    public override Type ProductionType => typeof(CompMakerRecord);
    public override string IdentityPrefix => "MakerRecordTest-";
    public override string EvidenceFolder => "MakerRecordTests";
    // The cases expect the colony's faction and settlement names the runner gives from this.
    public override string ColonyName => "Maker Record Test Colony";
    // Every mod log line starts with this; the display name alone would also match the runner's own "[Maker Record tests]".
    public override string ErrorMarker => "[Maker Record]";
    public override bool FailOnModErrors => true;
    // Keep equal to deploy.ps1's folders and devtests.json's runtimeFolders.
    public override string[] RuntimeFolders => new[] { "About", "1.6", "1.7", "Languages" };
    public override string[] RuntimeFiles => new[] { "LoadFolders.xml", "LICENSE" };

    public override IEnumerable<Batch> CreateBatches() => new Batch[] { new StartupBatch(), new StampingBatch(), new HookBatch(), new SavesBatch(), new GeneratedBatch() };

    // startup first: it reads startup from the game's log, which keeps only the newest 1000 messages.
    public override IEnumerable<string> RunAll => new[] { "makerrecord-startup", "makerrecord-stamping", "makerrecord-hook", "makerrecord-saves", "makerrecord-generated" };
}
