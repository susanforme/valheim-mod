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
    $split = @{ name = 'test'; path = 'source.zip.001'; parts = 2 }
    $joined = Join-Path $sandbox 'joined.zip'
    [IO.File]::WriteAllText("$sandbox/source.zip.001", 'first')
    [IO.File]::WriteAllText("$sandbox/source.zip.002", 'second')
    [IO.File]::WriteAllText("$sandbox/expected", 'firstsecond')
    $split.archiveSha256 = Get-Hash "$sandbox/expected"
    Join-SplitZip $sandbox $split $joined
    if ([IO.File]::ReadAllText($joined) -cne 'firstsecond') { throw 'ZIP parts out of order' }
    foreach ($failure in @('Missing ZIP part', 'Split ZIP SHA-256 mismatch')) {
        if ($failure -eq 'Missing ZIP part') { $split.parts = 3 }
        else { $split.parts = 2; [IO.File]::WriteAllText("$sandbox/source.zip.002", 'changed') }
        try {
            Join-SplitZip $sandbox $split $joined
            throw 'Accepted an invalid split ZIP'
        } catch {
            if ($_.Exception.Message -notlike "$failure*") { throw }
        }
    }
    $game = Join-Path $sandbox 'Test Game'
    $data = Join-Path $sandbox 'Local/Valheim-Modpack'
    $saves = Join-Path $sandbox 'LocalLow/IronGate/Valheim'
    $payloadRoot = Join-Path $sandbox 'source'
    foreach ($dir in @($game, $data, $saves, $payloadRoot)) { [void][IO.Directory]::CreateDirectory($dir) }
    [IO.File]::WriteAllText("$game/valheim.exe", 'game')
    [IO.File]::WriteAllText("$saves/world.db", 'world')
    [IO.File]::WriteAllText("$game/unrelated.txt", 'keep')
    $native = 'valheim_Data/Plugins/x86_64/VupLightFSR.dll'
    if ((Get-InstallPath 'kewb-Valheim_Universal_Upscaler' $native) -cne $native -or
        (Get-InstallPath 'Other-Mod' $native) -notlike 'BepInEx/plugins/*') {
        throw 'Unexpected native plugin mapping'
    }
    $blocked = $false
    try { Get-PayloadPath $game 'valheim_Data/Plugins/x86_64/Other.dll' | Out-Null }
    catch { $blocked = $true }
    if (!$blocked) { throw 'Unexpected access to other game plugins' }
    $files = @(
        foreach ($name in @('BepInEx/core/test.dll','BepInEx/plugins/pack.dll','BepInEx/config/test.cfg','winhttp.dll','dxgi.dll',$native)) {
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
    [IO.File]::WriteAllText("$game/dxgi.dll", 'other')
    $files = @($files | Where-Object { $_.path -notin @('dxgi.dll', $native) })
    Invoke-TestInstall deselect
    if ([IO.File]::Exists("$game/$native") -or [IO.File]::ReadAllText("$game/dxgi.dll") -ne 'other') {
        throw 'Incorrect removal of optional upscaler files'
    }
    Restore-Modpack $game (Read-Json "$sandbox/deselect/transaction.json")
    if ([IO.File]::ReadAllText("$game/$native") -ne 'pack') { throw 'Native plugin rollback failed' }
    Write-Output 'Incremental upgrade, destructive reinstall, backups, failure rollback and cleanup passed.'
} finally {
    Remove-Item -LiteralPath $sandbox -Force -Recurse
}
