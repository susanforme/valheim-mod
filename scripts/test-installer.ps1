#requires -Version 5.1
param([string]$Worker = (Join-Path $PSScriptRoot 'build.ps1'))

$ErrorActionPreference = 'Stop'
$sandbox = Join-Path ([IO.Path]::GetTempPath()) ('valheim-install-test-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($sandbox)
try {
    # Load the packaged worker without installing anything. All test data, including
    # the simulated saves and backup location, belongs to this disposable tree.
    . $Worker -Mode Detect -WorkDirectory $sandbox
    function Get-SteamRoot { return $null }
    $game = Join-Path $sandbox 'Test Game'
    $data = Join-Path $sandbox 'Local/Valheim-Modpack'
    $saves = Join-Path $sandbox 'LocalLow/IronGate/Valheim'
    $payloadRoot = Join-Path $sandbox 'source'
    foreach ($dir in @($game, $data, $saves, $payloadRoot)) { [void][IO.Directory]::CreateDirectory($dir) }
    [IO.File]::WriteAllText("$game/valheim.exe", 'game')
    [IO.File]::WriteAllText("$saves/world.db", 'world')
    [IO.File]::WriteAllText("$game/unrelated.txt", 'keep')
    $files = @(
        foreach ($name in @('BepInEx/core/test.dll','BepInEx/plugins/pack.dll','BepInEx/config/test.cfg','winhttp.dll')) {
            $sourceFile = Join-Path $payloadRoot $name
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($sourceFile))
            [IO.File]::WriteAllText($sourceFile, 'pack')
            [pscustomobject]@{ path = $name; sha256 = Get-Hash $sourceFile; size = 4 }
        }
    )
    function Invoke-TestInstall([string]$Name, [switch]$Clean, [switch]$NoBackup) {
        $work = Join-Path $sandbox $Name
        [void][IO.Directory]::CreateDirectory($work)
        Save-Json "$work/manifest.json" @{ version = '1.0.0'; files = $files }
        $zip = [IO.Compression.ZipFile]::Open("$work/valheim-payload.zip", 'Create')
        try {
            foreach ($file in $files) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $payloadRoot $file.path), $file.path)
            }
        } finally { $zip.Dispose() }
        $DestructiveInstallConfirmed = $Clean
        $SkipBackup = $NoBackup
        Update-Game $false $game $work $data
    }
    function Assert-Original {
        if ([IO.File]::ReadAllText("$game/BepInEx/config/test.cfg") -ne 'personal' -or
            [IO.File]::ReadAllText("$game/BepInEx/plugins/user.dll") -ne 'custom' -or
            ![IO.Directory]::Exists("$game/BepInEx/cache/empty")) { throw 'Original MOD tree was not preserved' }
    }
    function Assert-Clean {
        if ([IO.File]::Exists("$game/BepInEx/plugins/user.dll") -or [IO.Directory]::Exists("$game/BepInEx/cache") -or
            [IO.File]::ReadAllText("$game/unrelated.txt") -ne 'keep' -or
            [IO.File]::ReadAllText("$game/valheim.exe") -ne 'game' -or
            [IO.File]::ReadAllText("$saves/world.db") -ne 'world') { throw 'Incorrect cleanup scope' }
        foreach ($file in $files) {
            if ((Get-Hash (Join-Path $game $file.path)) -ne $file.sha256) { throw "Missing package file: $($file.path)" }
        }
    }

    Invoke-TestInstall initial -NoBackup
    [IO.File]::WriteAllText("$game/BepInEx/config/test.cfg", 'personal')
    [IO.File]::WriteAllText("$game/BepInEx/plugins/user.dll", 'custom')
    [void][IO.Directory]::CreateDirectory("$game/BepInEx/cache/empty")
    Invoke-TestInstall normal -NoBackup
    Assert-Original
    Invoke-TestInstall rollback -Clean -NoBackup
    Assert-Clean
    $tx = Read-Json "$sandbox/rollback/transaction.json"
    if (!$tx.temporary -or [IO.Directory]::Exists("$data/Backups")) { throw 'Unexpected permanent backup' }
    Restore-Modpack $game $tx
    Assert-Original

    # Fail the first deploy write after moving the old tree.
    $failed = $false
    try {
        & {
            function Copy-PackFile([string]$From, [string]$To) {
                if ($To.StartsWith("$game") -and $To.Contains('BepInEx')) { throw 'Simulated write failure' }
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($To))
                [IO.File]::Copy($From, $To, $true)
            }
            Invoke-TestInstall interrupted -Clean -NoBackup
        }
    } catch {
        if ($_.Exception.Message -ne 'Simulated write failure') { throw }
        $failed = $true
    }
    if (!$failed) { throw 'Missing failure injection' }
    Assert-Original
    Invoke-TestInstall complete -Clean
    Assert-Clean
    $tx = Read-Json "$sandbox/complete/transaction.json"
    Complete-Modpack $game $tx $data
    if ([IO.Directory]::Exists((Get-PreviousTree $game $tx)) -or
        [IO.File]::ReadAllText("$($tx.backup)/game/BepInEx/plugins/user.dll") -ne 'custom' -or
        [IO.File]::ReadAllText("$($tx.backup)/saves/local/world.db") -ne 'world') { throw 'Backup or cleanup failed' }
    Write-Output 'Incremental upgrade, destructive reinstall, backups, failure rollback and cleanup passed.'
} finally {
    Remove-Item -LiteralPath $sandbox -Force -Recurse
}
