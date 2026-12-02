# Builds both game versions and copies the runtime files to the local RimWorld Mods folder.
# Replaces the deployed copies of these folders.
$ErrorActionPreference = "Stop"

# The shared deploy functions live in the RimWorld workspace. An absolute default, so a git worktree finds them too.
$sharedRoot = if ($env:RIMWORLD_SHARED_ROOT) { $env:RIMWORLD_SHARED_ROOT } else { "E:\Coding\Rimworld\_Shared" }
. (Join-Path $sharedRoot "RimWorldModTools.ps1")

$project = Join-Path $PSScriptRoot "Source\MakerRecord.csproj"

# Claim the shared RimWorld install for this checkout first, so this deploy cannot overwrite a tree another checkout is testing.
python (Join-Path $PSScriptRoot "tools\mr_test.py") lease take --purpose deploy
if ($LASTEXITCODE -ne 0) { throw "Another checkout holds the RimWorld install; see the message above, or run: python tools/mr_test.py status" }

Invoke-RimWorldDotNetBuild -ProjectPath $project -BuildArguments @('/p:UseSharedCompilation=false', '/p:RimWorldVersion=1.6')

# Runtime folders copied to the Mods folder. Keep this list equal to DevTests/devtests.json runtimeFolders.
$folders = @("About", "1.6", "1.7", "Languages") |
    Where-Object { Test-Path -LiteralPath (Join-Path $PSScriptRoot $_) }

Invoke-RimWorldModDeploy `
    -ModName "Maker Record" `
    -SourceRoot $PSScriptRoot `
    -BuildPath $project `
    -Configuration "Release" `
    -Folders $folders `
    -Files @("LoadFolders.xml", "LICENSE") `
    -RemoveFilePatterns @("*.pdb")
