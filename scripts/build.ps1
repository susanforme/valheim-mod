#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Build', 'BuildMod', 'Detect', 'Install', 'Uninstall', 'Rollback', 'Finalize')]
    [string]$Mode = 'Build',
    [string]$Profile = 'profiles/valheim.json',
    [string]$Project,
    [string]$ReleaseVersion,
    [string]$Compiler,
    [switch]$StageOnly,
    [switch]$DestructiveInstallConfirmed,
    [switch]$SkipBackup,
    [switch]$ReportProgress,
    [string]$GameDirectory,
    [string]$WorkDirectory,
    [string]$SetupFile,
    [string]$ModSelectionFile
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$loaderFiles = @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version')
# Only these files from the Normal distribution may live outside BepInEx.
$upscalerMod = 'kewb-Valheim_Universal_Upscaler'
$upscalerFiles = @(
    'NVUnityPlugin.dll'
    'amd_fidelityfx_denoiser_dx12.dll'
    'amd_fidelityfx_framegeneration_dx12.dll'
    'amd_fidelityfx_loader_dx12.dll'
    'amd_fidelityfx_loader_vk.dll'
    'amd_fidelityfx_upscaler_dx12.dll'
    'amd_fidelityfx_upscaler_vk.dll'
    'dxgi.dll'
    'libxell.dll'
    'libxess.dll'
    'libxess_fg.dll'
    'licenses/AMD-Anti-Lag-2/LICENSE.txt'
    'licenses/AMD-FSR/3rdpartynotice.txt'
    'licenses/AMD-FSR/Kits/FidelityFX/docs/license.txt'
    'licenses/AMD-FSR/docs/license.txt'
    'licenses/Intel-XeSS/LICENSE.txt'
    'licenses/Intel-XeSS/third-party-programs.txt'
    'licenses/Microsoft-Agility-SDK/LICENSE-CODE.txt'
    'licenses/Microsoft-Agility-SDK/LICENSE.txt'
    'licenses/NVIDIA-DLSS/nvngx_dlss.license.txt'
    'licenses/NVIDIA-Reflex/reflex.license.txt'
    'licenses/NVIDIA-Streamline/3rd-party-licenses.txt'
    'licenses/NVIDIA-Streamline/license.txt'
    'licenses/RenoDX-Prism/LICENSE.txt'
    'nvngx_dlss.dll'
    'nvngx_dlssd.dll'
    'nvngx_dlssg.dll'
    'valheim_Data/Plugins/x86_64/VupLightFSR.dll'
    'valheim_Data/Plugins/x86_64/VupLightNR.dll'
    'valheim_Data/Plugins/x86_64/VupLightXeSS.dll'
    'vup_light_agility/D3D12Core.dll'
    'vup_light_host.dll'
    'vup_light_streamline/NvLowLatencyVk.dll'
    'vup_light_streamline/nvngx_dlss.dll'
    'vup_light_streamline/nvngx_dlssd.dll'
    'vup_light_streamline/nvngx_dlssg.dll'
    'vup_light_streamline/sl.common.dll'
    'vup_light_streamline/sl.dlss.dll'
    'vup_light_streamline/sl.dlss_d.dll'
    'vup_light_streamline/sl.dlss_g.dll'
    'vup_light_streamline/sl.interposer.dll'
    'vup_light_streamline/sl.pcl.dll'
    'vup_light_streamline/sl.reflex.dll'
    'vup-light-installed.tsv'
)
$installedManifest = '.valheim-modpack/manifest.json'
# Keep the old editable recipe until AllInOne has imported it on first launch.
$configPathPattern = '^BepInEx/(?:config/|plugins/ishid4-BetterArchery/BetterArcheryRecipes\.json$)'
$versionPattern = '[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?'
$packagePattern = '[A-Za-z0-9_]+-[A-Za-z0-9_]+'
$loaderMod = 'denikson-BepInExPack_Valheim'
$utf8 = New-Object Text.UTF8Encoding($true)
$setupPayloadMarker = [Text.Encoding]::ASCII.GetBytes('ValheimPayloadV1')
$installerBackupLimit = 3

function Get-SafePath([string]$Root, [string]$Relative) {
    $path = $Root
    foreach ($part in ($Relative -split '[/\\]')) {
        if (!$part -or $part -match '[<>:"|?*\x00-\x1f]|[ .]$|^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(\.|$)') {
            throw "相对路径无效：$Relative"
        }
        $path = Join-Path $path $part
        $item = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "检测到符号链接或目录联接点：$path"
        }
    }
    return $path
}

function Get-TreeFiles([string]$Directory) {
    foreach ($item in (Get-ChildItem -LiteralPath $Directory -Force)) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "检测到符号链接或目录联接点：$($item.FullName)"
        }
        if ($item.PSIsContainer) { Get-TreeFiles $item.FullName }
        else { $item }
    }
}

function Copy-PackFile([string]$From, [string]$To) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($To))
    [IO.File]::Copy($From, $To, $true)
}

function Add-SetupPayload([string]$Setup, [string]$Payload) {
    # The footer stores the ZIP length and marker so the worker can read it from the original setup EXE.
    $stream = [IO.File]::Open($Setup, 'Append', 'Write')
    try {
        $archive = [IO.File]::OpenRead($Payload)
        try {
            $archive.CopyTo($stream)
            $length = [BitConverter]::GetBytes($archive.Length)
            $stream.Write($length, 0, $length.Length)
            $stream.Write($setupPayloadMarker, 0, $setupPayloadMarker.Length)
        } finally { $archive.Dispose() }
    } finally { $stream.Dispose() }
}

function Copy-MissingConfig([string]$From, [string]$To) {
    $temporary = Join-Path ([IO.Path]::GetDirectoryName($To)) ('.valheim-config-' + [guid]::NewGuid())
    try {
        Copy-PackFile $From $temporary
        try {
            [IO.File]::Move($temporary, $To)
            return $true
        } catch [IO.IOException] {
            if ([IO.File]::Exists($To) -or [IO.Directory]::Exists($To)) { return $false }
            throw
        }
    } finally {
        [IO.File]::Delete($temporary)
    }
}

function Read-Json([string]$Path, [switch]$PreserveStrings) {
    $options = @{}
    if ($PreserveStrings -and $PSVersionTable.PSVersion -ge [version]'7.5') {
        $options.DateKind = 'String'
    }
    Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json @options
}

function Save-Json([string]$Path, $Object, [int]$Depth = 15) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    [IO.File]::WriteAllText($Path, (ConvertTo-Json -InputObject $Object -Depth $Depth -WarningAction Stop), $utf8)
}

function Get-Hash([string]$Path) {
    $sha256 = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($Path)
        try { [BitConverter]::ToString($sha256.ComputeHash($stream)).Replace('-', '') }
        finally { $stream.Dispose() }
    } finally { $sha256.Dispose() }
}

function Join-SplitZip([string]$Root, $Mod, [string]$Destination) {
    $prefix = $Mod.path.Substring(0, $Mod.path.Length - 3)
    $output = [IO.File]::Create($Destination)
    try {
        for ($i = 1; $i -le $Mod.parts; $i++) {
            $part = Get-SafePath $Root ($prefix + $i.ToString('000'))
            if (![IO.File]::Exists($part)) { throw "Missing ZIP part: $part" }
            $inputStream = [IO.File]::OpenRead($part)
            try { $inputStream.CopyTo($output) } finally { $inputStream.Dispose() }
        }
    } finally { $output.Dispose() }
    if ((Get-Hash $Destination) -ne $Mod.archiveSha256) { throw "Split ZIP SHA-256 mismatch for $($Mod.name)." }
}

function Get-ZipText($Zip, [string]$Name) {
    $entry = $Zip.GetEntry($Name)
    if (!$entry) { throw "压缩包内缺少文件：$Name" }
    $reader = New-Object IO.StreamReader($entry.Open())
    try { $reader.ReadToEnd() } finally { $reader.Dispose() }
}

function Write-ZipEntry($Entry, [string]$Destination, [switch]$Overwrite, [string]$ExpectedHash) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Destination))
    $mode = if ($Overwrite) { [IO.FileMode]::Create } else { [IO.FileMode]::CreateNew }
    # Create files with normal permissions even if an upstream ZIP stores unreadable entries.
    $source = $Entry.Open()
    try {
        $output = [IO.File]::Open($Destination, $mode, [IO.FileAccess]::Write)
        try {
            if (!$ExpectedHash) {
                $source.CopyTo($output)
                return
            }
            $sha256 = [Security.Cryptography.SHA256]::Create()
            try {
                $stream = [Security.Cryptography.CryptoStream]::new($output, $sha256, 'Write')
                try {
                    $source.CopyTo($stream)
                    $stream.FlushFinalBlock()
                    if ([BitConverter]::ToString($sha256.Hash).Replace('-', '') -ne $ExpectedHash) {
                        throw "安装文件校验失败：$($Entry.FullName)"
                    }
                } finally { $stream.Dispose() }
            } finally { $sha256.Dispose() }
        } finally { $output.Dispose() }
    } finally { $source.Dispose() }
}

function Get-InstallPath([string]$Name, [string]$Relative) {
    $parts = $Relative.Replace('\', '/').Split('/')
    if ($Name -eq $upscalerMod) {
        $path = $parts -join '/'
        if ($path -in $upscalerFiles -or $path -like 'BepInEx/plugins/ValheimUpscalerLight/*') { return $path }
        throw "Unexpected Valheim Universal Upscaler file: $path"
    }
    $leaf = $parts[-1]
    if ($parts.Count -eq 1 -and $leaf -in @('manifest.json', 'icon.png', 'README.md', 'CHANGELOG.md')) { return }
    if ($Name -eq $loaderMod) {
        if ($parts[0] -notin (@('BepInEx') + $loaderFiles)) {
            $parts = @($parts | Select-Object -Skip 1)
        }
        if ($parts.Count -and ($parts[0] -eq 'BepInEx' -or ($parts.Count -eq 1 -and $parts[0] -in $loaderFiles))) {
            return ($parts -join '/')
        }
        return
    }
    for ($i = 0; $i -lt $parts.Count - 1; $i++) {
        $folder = $parts[$i].ToLowerInvariant()
        $tail = $parts[($i + 1)..($parts.Count - 1)] -join '/'
        switch ($folder) {
            'config' { return "BepInEx/config/$tail" }
            'core' { return "BepInEx/core/$tail" }
            'slimvml' { return "BepInEx/SlimVML/$Name/$tail" }
            { $_ -in @('plugins', 'patchers', 'monomod') } { return "BepInEx/$folder/$Name/$tail" }
        }
    }
    if ($leaf.EndsWith('.mm.dll', [StringComparison]::OrdinalIgnoreCase)) {
        return "BepInEx/monomod/$Name/$leaf"
    }
    return "BepInEx/plugins/$Name/$leaf"
}

function Add-Package([string]$Path, $Mod, [string]$Payload, [string]$Assembly, [hashtable]$FileOwners, [string]$ProjectManifest) {
    $name = $Mod.name
    if ($name -eq $upscalerMod -and $Mod.source -ne 'Local') {
        throw 'Valheim Universal Upscaler requires a local Normal package.'
    }
    $directory = $Path -and [IO.Directory]::Exists($Path)
    $assemblyName = [IO.Path]::GetFileName($Assembly)
    $assemblyTarget = $null
    $zip = $null
    try {
        if (!$Path) { $files = @() }
        elseif ($directory) { $files = @(Get-TreeFiles $Path) }
        else {
            $zip = [IO.Compression.ZipFile]::OpenRead($Path)
            $files = @($zip.Entries | Where-Object Name)
        }
        $metadata = $null
        if ($zip) {
            $packageManifest = $files | Where-Object Name -eq 'manifest.json' |
                Sort-Object { $_.FullName.Length } | Select-Object -First 1
            if ($packageManifest) { $metadata = (Get-ZipText $zip $packageManifest.FullName) | ConvertFrom-Json }
        } elseif ($directory -and [IO.File]::Exists((Join-Path $Path 'manifest.json'))) {
            $metadata = Read-Json (Join-Path $Path 'manifest.json')
        }
        if (!$metadata -and $ProjectManifest -and [IO.File]::Exists($ProjectManifest)) {
            $metadata = Read-Json $ProjectManifest
        }
        $Mod.dependencies = @(foreach ($dependency in $metadata.dependencies) {
            if ($dependency -match "^($packagePattern)-($versionPattern)$") { $Matches[1] }
        })
        $count = 0
        foreach ($file in $files) {
            if ($directory) { $relative = $file.FullName.Substring($Path.Length + 1) }
            else { $relative = $file.FullName }
            # Validate even path components that package layout rules may drop.
            $null = Get-SafePath $Payload $relative
            $target = Get-InstallPath $Name $relative
            if (!$target) { continue }
            if ($Assembly -and [IO.Path]::GetFileName($target) -eq $assemblyName) {
                if ($assemblyTarget) { throw "Package $Name contains more than one copy of $assemblyName." }
                $assemblyTarget = $target
                continue
            }
            $destination = Get-SafePath $Payload $target
            if ([IO.File]::Exists($destination)) {
                throw "Package file collision at $target (package $Name)."
            }
            if ($directory) { Copy-PackFile $file.FullName $destination }
            else { Write-ZipEntry $file $destination }
            $FileOwners[$target] = $name
            $count++
        }
        if ($Assembly) {
            if (!$assemblyTarget) { $assemblyTarget = Get-InstallPath $Name $assemblyName }
            $destination = Get-SafePath $Payload $assemblyTarget
            if ([IO.File]::Exists($destination)) { throw "Package file collision at $assemblyTarget (package $Name)." }
            Copy-PackFile $Assembly $destination
            $FileOwners[$assemblyTarget] = $name
            $count++
            if ($assemblyName -eq 'AllInOne.dll') {
                $patcherTarget = "BepInEx/patchers/$name/AllInOne.Preloader.dll"
                $patcher = Get-SafePath (Split-Path $Assembly) 'AllInOne.Preloader.dll'
                $destination = Get-SafePath $Payload $patcherTarget
                if ([IO.File]::Exists($destination)) { throw "Package file collision at $patcherTarget." }
                Copy-PackFile $patcher $destination
                $FileOwners[$patcherTarget] = $name
                $count++
            }
        }
        if ($name -eq $upscalerMod) {
            foreach ($required in ($upscalerFiles + 'BepInEx/plugins/ValheimUpscalerLight/ValheimUpscaler.Light.dll')) {
                if ($FileOwners[$required] -ne $name) { throw "Missing Valheim Universal Upscaler file: $required" }
            }
        }
        if (!$count) { throw "No installable files found for $Name." }
    } finally {
        if ($zip) { $zip.Dispose() }
    }
}

function Get-InstallMods($Mods, [string]$SelectionFile) {
    $available = @{}
    $selected = @{}
    foreach ($mod in $Mods) {
        if (!$mod.enabled) { continue }
        $available[$mod.name] = $mod
        if ($mod.name -eq $loaderMod -or (!$SelectionFile -and $mod.defaultInstall -ne $false)) {
            $selected[$mod.name] = $true
        }
    }
    if ($SelectionFile) {
        foreach ($name in [IO.File]::ReadAllLines($SelectionFile)) {
            if (!$available.ContainsKey($name)) { throw "整合包中没有可选的 MOD：$name" }
            $selected[$name] = $true
        }
    }
    do {
        $count = $selected.Count
        foreach ($name in @($selected.Keys)) {
            foreach ($dependency in $available[$name].dependencies) {
                if ($available.ContainsKey($dependency)) { $selected[$dependency] = $true }
            }
        }
    } while ($selected.Count -gt $count)
    return $selected
}

function Add-ProfileConfig($Zip, [string]$Payload) {
    $seen = @{}
    foreach ($entry in ($Zip.Entries | Where-Object Name)) {
        $relative = $entry.FullName.Replace('\', '/')
        if ($relative -match '^config/') { $relative = "BepInEx/$relative" }
        if ($relative -notmatch '^BepInEx/config/') { continue }
        if ([IO.Path]::GetExtension($relative) -in @('.dll', '.exe', '.scr', '.com', '.pif', '.bat', '.cmd', '.ps1', '.vbs', '.vbe', '.js', '.jse', '.wsf', '.wsh', '.hta', '.msi', '.msix', '.sys', '.drv', '.cpl', '.ocx', '.lnk', '.reg', '.inf')) {
            continue
        }
        if ($seen.ContainsKey($relative)) { throw "Duplicate profile configuration: $relative" }
        $seen[$relative] = $true
        $destination = Get-SafePath $Payload $relative
        Write-ZipEntry $entry $destination -Overwrite
    }
}

function Test-ConfigName([string]$Name) {
    return $Name.Length -gt 0 -and $Name -eq $Name.Trim() -and $Name -notmatch '[=\[\]\\"''\x00-\x1f]'
}

function Add-JsonProfileConfigs($Configs, [string]$Payload, [string]$ProfileDirectory) {
    if ($null -eq $Configs) { return }
    if ($Configs -isnot [pscustomobject]) { throw 'Profile configs must be a JSON object.' }

    foreach ($config in $Configs.PSObject.Properties) {
        $name = $config.Name
        $extension = [IO.Path]::GetExtension($name)
        if ($extension -eq '.yml' -and $ProfileDirectory -and $config.Value -is [string] -and
            [IO.Path]::GetExtension($config.Value) -eq '.yml') {
            $source = Get-SafePath $ProfileDirectory $config.Value
            Copy-PackFile $source (Get-SafePath $Payload "BepInEx/config/$name")
            continue
        }
        if ($extension -in @('.json', '.txt') -and !$name.Contains('\')) {
            $path = Get-SafePath $Payload "BepInEx/config/$name"
            if ($extension -eq '.json') {
                Save-Json $path $config.Value -Depth 100
            } else {
                if ($config.Value -isnot [array]) { throw "Expected an array of lines in $name." }
                foreach ($line in $config.Value) {
                    if ($line -isnot [string] -or $line -match '[\r\n\x00]') {
                        throw "Expected single-line strings in $name."
                    }
                }
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
                [IO.File]::WriteAllLines($path, [string[]]$config.Value, $utf8)
            }
            continue
        }
        if ($name -match '[/\\]' -or $extension -ne '.cfg' -or $config.Value -isnot [pscustomobject]) {
            throw "Invalid profile config: $name. Use a .cfg filename and sections, or a relative .json or .txt path with '/' separators."
        }
        $path = Get-SafePath $Payload "BepInEx/config/$name"
        $lines = New-Object 'System.Collections.Generic.List[string]'
        foreach ($section in $config.Value.PSObject.Properties) {
            if (!(Test-ConfigName $section.Name) -or $section.Value -isnot [pscustomobject]) {
                throw "Invalid config section '$($section.Name)' in $name."
            }
            if (!@($section.Value.PSObject.Properties).Count) { continue }
            $lines.Add("[$($section.Name)]")
            foreach ($entry in $section.Value.PSObject.Properties) {
                $value = $entry.Value
                if (!(Test-ConfigName $entry.Name) -or $entry.Name.StartsWith('#')) {
                    throw "Invalid config key in $name [$($section.Name)]: $($entry.Name)"
                }
                if ($value -is [bool]) {
                    $value = $value.ToString().ToLowerInvariant()
                } elseif ($value -is [datetime]) {
                    $value = $value.ToString('o', [Globalization.CultureInfo]::InvariantCulture)
                } elseif ($value -is [ValueType] -and $value -is [IFormattable]) {
                    $value = $value.ToString($null, [Globalization.CultureInfo]::InvariantCulture)
                }
                if ($value -isnot [string] -or $value -match '[\x00-\x1f]') {
                    throw "Expected a single-line string, number, or boolean in $name [$($section.Name)]: $($entry.Name)"
                }
                $lines.Add("$($entry.Name) = $value")
            }
            $lines.Add('')
        }
        if (!$lines.Count) { continue }

        $newline = [Environment]::NewLine
        $text = $lines -join $newline
        if ([IO.File]::Exists($path)) {
            # BepInEx reads repeated sections in order and uses the last value for each key.
            $text = [IO.File]::ReadAllText($path) + $newline + $newline + $text
        }
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, $text, $utf8)
    }
}

function Build-LocalAssembly([string]$Project, [string]$Output) {
    if ([IO.Path]::GetExtension($Project) -ne '.csproj' -or ![IO.File]::Exists($Project)) {
        throw "Local MOD project must be an existing .csproj: $Project"
    }
    dotnet build $Project --configuration Release --output $Output --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Local MOD build failed: $Project" }

    $fileName = dotnet msbuild $Project -nologo -getProperty:TargetFileName -property:Configuration=Release
    if ($LASTEXITCODE -ne 0 -or $fileName -isnot [string] -or
        [IO.Path]::GetExtension($fileName) -ne '.dll' -or [IO.Path]::GetFileName($fileName) -cne $fileName) {
        throw "Could not determine the DLL output for $Project."
    }
    $assembly = Get-SafePath $Output $fileName
    if (![IO.File]::Exists($assembly)) { throw "Expected DLL was not built: $assembly" }
    $assembly
}

function Build-ModArchive([string]$Selection) {
    if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Build requires PowerShell 7.' }
    if ([string]::IsNullOrWhiteSpace($Selection)) { throw 'Supply a project name or repository-relative project path.' }

    $repo = Split-Path $PSScriptRoot
    $relative = $Selection.Trim().TrimEnd('/', '\')
    if ($relative -notmatch '[/\\]' -and [IO.Path]::GetExtension($relative) -ne '.csproj') {
        $relative = "src/$relative"
    }
    $projectPath = Get-SafePath $repo $relative
    if ([IO.Directory]::Exists($projectPath)) {
        $projects = @(Get-ChildItem -LiteralPath $projectPath -Filter '*.csproj' -File)
        if ($projects.Count -ne 1) { throw "Expected exactly one .csproj in $relative. Supply a project file path." }
        $projectPath = Get-SafePath $projectPath $projects[0].Name
    }
    if ([IO.Path]::GetExtension($projectPath) -ne '.csproj' -or ![IO.File]::Exists($projectPath)) {
        throw "Project not found: $relative"
    }

    $metadata = Get-SafePath (Split-Path $projectPath) 'package'
    $required = @('manifest.json', 'README.md', 'icon.png')
    foreach ($file in $required) {
        if (![IO.File]::Exists((Get-SafePath $metadata $file))) { throw "Missing package/$file for $relative." }
    }
    $manifest = Read-Json (Join-Path $metadata 'manifest.json')
    $packageVersion = '[0-9]+\.[0-9]+\.[0-9]+'
    if ($manifest.name -isnot [string] -or $manifest.name -notmatch '^[A-Za-z0-9_]{1,128}$' -or
        $manifest.version_number -isnot [string] -or $manifest.version_number -notmatch "^$packageVersion$" -or
        $manifest.description -isnot [string] -or $manifest.description.Length -gt 250 -or
        $manifest.website_url -isnot [string] -or $manifest.dependencies -isnot [array]) {
        throw "Invalid Thunderstore manifest for $relative."
    }
    foreach ($dependency in $manifest.dependencies) {
        if ($dependency -isnot [string] -or $dependency -notmatch "^$packagePattern-$packageVersion$") {
            throw "Invalid Thunderstore dependency: $dependency"
        }
    }
    $icon = [IO.File]::ReadAllBytes((Join-Path $metadata 'icon.png'))
    if ($icon.Length -lt 24 -or [BitConverter]::ToString($icon, 0, 8) -ne '89-50-4E-47-0D-0A-1A-0A' -or
        [Text.Encoding]::ASCII.GetString($icon, 12, 4) -cne 'IHDR' -or
        [BitConverter]::ToString($icon, 16, 8) -ne '00-00-01-00-00-00-01-00') {
        throw 'package/icon.png must be a 256×256 PNG.'
    }

    $stage = Join-Path ([IO.Path]::GetTempPath()) ("valheim-mod-" + [guid]::NewGuid())
    $package = Join-Path $stage 'package'
    [void][IO.Directory]::CreateDirectory($package)
    try {
        $assembly = Build-LocalAssembly $projectPath (Join-Path $stage 'build')
        foreach ($file in $required) {
            Copy-PackFile (Join-Path $metadata $file) (Join-Path $package $file)
        }
        Copy-PackFile $assembly (Join-Path $package "plugins/$([IO.Path]::GetFileName($assembly))")
        if ([IO.Path]::GetFileName($assembly) -eq 'AllInOne.dll') {
            $patcher = Get-SafePath (Split-Path $assembly) 'AllInOne.Preloader.dll'
            Copy-PackFile $patcher (Join-Path $package 'patchers/AllInOne.Preloader.dll')
        }
        $fileName = "$($manifest.name)-$($manifest.version_number).zip"
        $archive = Join-Path $stage $fileName
        [IO.Compression.ZipFile]::CreateFromDirectory($package, $archive, [IO.Compression.CompressionLevel]::Optimal, $false)
        $zipPath = Get-SafePath $repo "dist-mod/$fileName"
        Copy-PackFile $archive $zipPath
        [pscustomobject]@{ Name = $manifest.name; Version = $manifest.version_number; ZipPath = $zipPath }
    } finally {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

function Get-HttpsUri([string]$Url) {
    $uri = $null
    if (![uri]::TryCreate($Url, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -ne 'https' -or $uri.UserInfo) {
        throw 'Use a direct HTTPS download link without embedded username or password.'
    }
    $uri
}

function Save-SharedProfile([guid]$Code, [string]$Path) {
    $response = "$Path.txt"
    foreach ($provider in @('thunderstore.io', 'hexium.gg')) {
        try {
            Invoke-WebRequest -Uri "https://$provider/api/experimental/legacyprofile/get/$Code/" -OutFile $response -TimeoutSec 60
        } catch {
            if ($_.Exception.Response.StatusCode -eq 404) { continue }
            throw "Could not download the profile share code from $provider."
        }
        $header, $encoded = [IO.File]::ReadAllText($response) -split '\r?\n', 2
        if ($header -cne '#r2modman' -or !$encoded) { throw 'Invalid response for the profile share code.' }
        try {
            $archive = [Convert]::FromBase64String($encoded)
        } catch {
            throw 'The profile share code returned an invalid archive.'
        }
        [IO.File]::WriteAllBytes($Path, $archive)
        return
    }
    throw 'Profile share code not found on Thunderstore or Hexium.'
}

function Build-Modpack {
    if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Build requires PowerShell 7.' }
    $repo = Split-Path $PSScriptRoot
    $fromUrl = $Profile -match '^[a-z][a-z0-9+.-]*://'
    $shareCode = [guid]::Empty
    $fromCode = [guid]::TryParseExact($Profile, 'D', [ref]$shareCode) -or
        [guid]::TryParseExact($Profile, 'N', [ref]$shareCode)
    $fromRemote = $fromCode -or $fromUrl
    $stage = Join-Path ([IO.Path]::GetTempPath()) ("valheim-build-" + [guid]::NewGuid())
    $payload = Join-Path $stage 'payload'
    [void][IO.Directory]::CreateDirectory($payload)
    $zip = $null
    try {
        if ($fromCode) {
            $inputPath = Join-Path $stage 'shared.r2z'
            Save-SharedProfile $shareCode $inputPath
            $extension = '.r2z'
            $profileLabel = 'shared.r2z'
        } elseif ($fromUrl) {
            $uri = Get-HttpsUri $Profile
            $inputPath = Join-Path $stage 'downloaded-profile'
            try {
                Invoke-WebRequest -Uri $uri -OutFile $inputPath -TimeoutSec 60
            } catch {
                throw 'Could not download the profile. Check that the HTTPS link is accessible from the runner.'
            }
            # Inspect the downloaded bytes so redirects and query strings do not determine the format.
            $extension = '.json'
            $stream = [IO.File]::OpenRead($inputPath)
            try {
                if ($stream.ReadByte() -eq 0x50 -and $stream.ReadByte() -eq 0x4B -and
                    $stream.ReadByte() -eq 0x03 -and $stream.ReadByte() -eq 0x04) {
                    $extension = '.r2z'
                }
            } finally { $stream.Dispose() }
            $profileLabel = "downloaded$extension"
        } else {
            $inputPath = Get-SafePath $repo $Profile
            $extension = [IO.Path]::GetExtension($inputPath)
            $profileLabel = $Profile.Replace('\', '/')
        }

        switch ($extension) {
            '.r2z' {
                if (!(Get-Module -ListAvailable -Name powershell-yaml | Where-Object Version -eq '0.4.12')) {
                    Install-Module powershell-yaml -RequiredVersion 0.4.12 -Repository PSGallery -Scope CurrentUser -Force
                }
                Import-Module powershell-yaml -RequiredVersion 0.4.12
                $zip = [IO.Compression.ZipFile]::OpenRead($inputPath)
                $spec = ConvertFrom-Yaml (Get-ZipText $zip 'export.r2x')
                if ($spec.community -and $spec.community -ne 'valheim') { throw 'Profile is not for Valheim.' }
                $entries = @($spec.mods | Where-Object { $null -ne $_ })
            }
            '.json' {
                try {
                    $spec = Read-Json $inputPath -PreserveStrings
                } catch {
                    if ($fromUrl) { throw 'The download did not return a Valheim .r2z archive or valid JSON.' }
                    throw
                }
                $entries = @($spec.mods | Where-Object { $null -ne $_ })
                foreach ($dependency in $spec.dependencies) {
                    if ($dependency -notmatch "^($packagePattern)-($versionPattern)$") {
                        throw "Invalid Thunderstore dependency: $dependency"
                    }
                    $entries += @{ name = $Matches[1]; version = $Matches[2]; source = 'Thunderstore' }
                }
            }
            default { throw 'Use a repository-relative .r2z or .json path, HTTPS download link, or r2modman share code.' }
        }

        if ($fromRemote -and ($entries | Where-Object { $_.source -eq 'Local' })) {
            throw 'Declare Local MODs in the repository local-mods.json when using a download link or share code.'
        }
        if ($extension -eq '.r2z' -or $fromRemote) {
            $localPath = Get-SafePath $repo 'local-mods.json'
            if (Test-Path -LiteralPath $localPath -PathType Leaf) {
                foreach ($mod in (Read-Json $localPath).mods) {
                    if ($mod.source -notin @('Local', 'Url')) { throw 'local-mods.json accepts only Local and Url entries.' }
                    $entries += $mod
                }
            }
        }

        $packVersion = $ReleaseVersion
        if (!$packVersion) { $packVersion = $spec.version }
        if (!$packVersion) { $packVersion = $spec.version_number }
        if (!$packVersion) { $packVersion = (Read-Json (Join-Path $repo 'version.json')).version }
        if ($packVersion -notmatch "^$versionPattern$") { throw "Invalid modpack version: $packVersion" }
        $commit = $env:GITHUB_SHA
        if (!$commit -and (Test-Path -LiteralPath (Join-Path $repo '.git'))) {
            $commit = git -C $repo rev-parse HEAD
            if ($LASTEXITCODE -ne 0) { throw 'Could not read the current Git commit.' }
        }

        $mods = @{}
        $downloads = @{}
        $fileOwners = @{}
        foreach ($entry in $entries) {
            $name = $entry.name
            $source = $entry.source
            if (!$source) { $source = 'Thunderstore' }
            $source = switch ($source) {
                'Thunderstore' { 'Thunderstore' }
                'Hexium' { 'Hexium' }
                'Local' { 'Local' }
                'Url' { 'Url' }
                default { throw "Unsupported MOD source: $source" }
            }
            $allowedName = $packagePattern
            if ($source -in @('Local', 'Url')) { $allowedName = '[A-Za-z0-9_-]+' }
            if ($name -notmatch "^$allowedName$") { throw "Invalid MOD name: $name" }
            $version = $entry.version
            if (!$version) { $version = $entry.versionNumber }
            if ($version -isnot [string] -and $null -ne $version) {
                $pre = if ($version.pre) { "-$($version.pre)" } else { '' }
                $version = "$($version.major).$($version.minor).$($version.patch)$pre"
            }
            if ($version -notmatch "^$versionPattern$") { throw "Invalid version for $name." }
            if ($null -ne $entry.enabled -and $entry.enabled -isnot [bool]) {
                throw "Invalid enabled value for $name."
            }
            if ($null -ne $entry.defaultInstall -and $entry.defaultInstall -isnot [bool]) {
                throw "Invalid defaultInstall value for $name."
            }
            if ($name -eq $loaderMod -and $entry.defaultInstall -eq $false) {
                throw "$loaderMod must be installed by default."
            }
            if ($null -ne $entry.installLabel -and ($entry.installLabel -isnot [string] -or $entry.installLabel -match '[|\x00-\x1f]')) {
                throw "Invalid installLabel value for $name."
            }
            $mod = [ordered]@{
                name = $name
                version = $version
                source = $source
                enabled = $entry.enabled -ne $false
                defaultInstall = $entry.defaultInstall -ne $false
            }
            if ($entry.installLabel) { $mod.installLabel = $entry.installLabel }
            if ($source -eq 'Local') {
                if (!$entry.path -and !$entry.project) { throw "Missing repository path or project for $name." }
                if ($entry.path) { $mod.path = $entry.path }
                if ($entry.path -match '\.zip\.001$') {
                    if ($entry.parts -notmatch '^[1-9][0-9]{0,2}$' -or $entry.sha256 -notmatch '^[a-fA-F0-9]{64}$') {
                        throw "Split ZIP requires a part count and SHA-256 for $name."
                    }
                    $mod.parts = [int]$entry.parts
                    $mod.archiveSha256 = $entry.sha256
                }
                if ($entry.project) { $mod.project = $entry.project }
                $mod.commit = $commit
            }
            if ($source -eq 'Url') {
                $uri = Get-HttpsUri $entry.url
                if ($entry.sha256 -and $entry.sha256 -notmatch '^[a-fA-F0-9]{64}$') {
                    throw "Invalid ZIP SHA-256 for $name."
                }
                $downloads[$name] = @{ Uri = $uri; Sha256 = $entry.sha256 }
                $mod.downloadHost = $uri.Host
            }
            if ($mods.ContainsKey($name)) { throw "Duplicate MOD: $name" }
            $mods[$name] = $mod
        }

        foreach ($mod in ($mods.Values | Sort-Object { $_.name })) {
            if (!$mod.enabled) { continue }
            Write-Host "[$($mod.source)] $($mod.name) $($mod.version)"
            $package = $null
            $assembly = $null
            $projectManifest = $null
            if ($mod.source -eq 'Local') {
                if ($mod.parts) {
                    $package = Join-Path $stage 'package.zip'
                    Join-SplitZip $repo $mod $package
                } elseif ($mod.path) {
                    $package = Get-SafePath $repo $mod.path
                    if (![IO.Directory]::Exists($package) -and ([IO.Path]::GetExtension($package) -ne '.zip' -or ![IO.File]::Exists($package))) {
                        throw "Local MOD must be an existing directory or .zip: $($mod.path)"
                    }
                }
                if ($mod.project) {
                    $projectPath = Get-SafePath $repo $mod.project
                    $projectManifest = Get-SafePath (Split-Path $projectPath) 'package/manifest.json'
                    $assembly = Build-LocalAssembly $projectPath (Join-Path $stage "build/$($mod.name)")
                }
            }
            $download = $downloads[$mod.name]
            if ($download) {
                $package = Join-Path $stage 'package.zip'
                try {
                    Invoke-WebRequest -Uri $download.Uri -OutFile $package -TimeoutSec 60 -MaximumRetryCount 2 -RetryIntervalSec 2
                } catch {
                    throw "Could not download the ZIP for $($mod.name) from $($mod.downloadHost)."
                }
                $mod.archiveSha256 = Get-Hash $package
                if ($download.Sha256 -and $mod.archiveSha256 -ne $download.Sha256) {
                    throw "ZIP SHA-256 mismatch for $($mod.name)."
                }
            } elseif ($mod.source -in @('Thunderstore', 'Hexium')) {
                $owner, $name = $mod.name -split '-', 2
                $url = if ($mod.source -eq 'Hexium') { "https://cdn.hexium.gg/uploads/$owner/$name/$($mod.version).zip" }
                else { "https://thunderstore.io/package/download/$owner/$name/$($mod.version)/" }
                $package = Join-Path $stage 'package.zip'
                Invoke-WebRequest -Uri $url -OutFile $package -MaximumRetryCount 2 -RetryIntervalSec 2
                $mod.url = $url
                $mod.archiveSha256 = Get-Hash $package
            }
            Add-Package $package $mod $payload $assembly $fileOwners $projectManifest
        }
        if ($zip) { Add-ProfileConfig $zip $payload }
        if ($extension -eq '.json') {
            $profileDirectory = if (!$fromRemote) { Split-Path $inputPath }
            Add-JsonProfileConfigs $spec.configs $payload $profileDirectory
            if ($null -ne $spec.configOwners -and $spec.configOwners -isnot [pscustomobject]) {
                throw 'Profile configOwners must be a JSON object.'
            }
            if ($spec.configOwners) {
                foreach ($owner in $spec.configOwners.PSObject.Properties) {
                    $path = "BepInEx/config/$($owner.Name)"
                    if (!$spec.configs -or !$spec.configs.PSObject.Properties[$owner.Name] -or
                        $owner.Value -isnot [string] -or !$mods.ContainsKey($owner.Value)) {
                        throw "Invalid config owner for $path."
                    }
                    if ([IO.File]::Exists((Get-SafePath $payload $path))) { $fileOwners[$path] = $owner.Value }
                }
            }
        }
        if (!(Test-Path -LiteralPath (Join-Path $payload 'winhttp.dll') -PathType Leaf) -or
            !(Test-Path -LiteralPath (Join-Path $payload 'doorstop_config.ini') -PathType Leaf) -or
            !(Test-Path -LiteralPath (Join-Path $payload 'BepInEx/core') -PathType Container)) {
            throw 'Include an enabled denikson-BepInExPack_Valheim package in the profile.'
        }

        $sortedMods = @($mods.Values | Sort-Object { $_.name })
        $defaults = Get-InstallMods $sortedMods
        $optional = @($sortedMods | Where-Object { $_.enabled -and !$_.defaultInstall })
        foreach ($mod in $optional) {
            if ($defaults.ContainsKey($mod.name)) { throw "Default MODs require the default-off MOD $($mod.name)." }
        }
        $files = @(Get-TreeFiles $payload | Sort-Object FullName | ForEach-Object {
            $relative = $_.FullName.Substring($payload.Length + 1).Replace('\', '/')
            $file = [ordered]@{
                path = $relative
                sha256 = Get-Hash $_.FullName
                size = $_.Length
            }
            if ($fileOwners.ContainsKey($relative)) { $file.mod = $fileOwners[$relative] }
            $file
        })
        $manifest = [ordered]@{
            version = $packVersion
            profile = $profileLabel
            commit = $commit
            mods = $sortedMods
            files = $files
        }
        if ($fromRemote) { $manifest.profileSha256 = Get-Hash $inputPath }
        $manifestPath = Join-Path $stage 'manifest.json'
        Save-Json $manifestPath $manifest
        $payloadZip = Join-Path $stage 'valheim-payload.zip'
        [IO.Compression.ZipFile]::CreateFromDirectory($payload, $payloadZip, [IO.Compression.CompressionLevel]::Optimal, $false)
        if ($StageOnly) {
            $output = Join-Path $repo 'dist-stage'
            Copy-PackFile $payloadZip (Join-Path $output 'valheim-payload.zip')
        } else {
            $output = Join-Path $repo 'dist'
            if (!$IsWindows) { throw 'Compile on Windows or use -StageOnly to verify the payload.' }
            if (!$Compiler) {
                $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
                if ($command) { $Compiler = $command.Source }
                else { $Compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe' }
            }
            if (!(Test-Path -LiteralPath $Compiler -PathType Leaf)) { throw 'Inno Setup 6.5+ was not found. Pass -Compiler.' }
            $language = Join-Path (Split-Path $Compiler) 'Languages/ChineseSimplified.isl'
            if (!(Test-Path -LiteralPath $language -PathType Leaf)) {
                $language = Join-Path $stage 'ChineseSimplified.isl'
                Invoke-WebRequest 'https://raw.githubusercontent.com/jrsoftware/issrc/fa7ef7b755340281c0052f780239d94d4d26438b/Files/Languages/ChineseSimplified.isl' -OutFile $language
            }
            [IO.File]::WriteAllText((Join-Path $stage 'manage.ps1'), [IO.File]::ReadAllText($PSCommandPath), $utf8)
            $options = @(foreach ($mod in ($sortedMods | Where-Object enabled | Sort-Object { $_.defaultInstall }, { $_.name })) {
                $state = if ($mod.name -eq $loaderMod) { '2' } elseif ($mod.defaultInstall) { '1' } else { '0' }
                $label = if ($mod.installLabel) { $mod.installLabel } else { $mod.name }
                if ($profileLabel -eq 'profiles/valheim.json' -and $label -notmatch '[\u4e00-\u9fff]') {
                    throw "整合包的安装选项缺少中文名：$($mod.name)"
                }
                "$state|$($mod.name)|$label"
            })
            [IO.File]::WriteAllLines((Join-Path $stage 'mod-options.txt'), [string[]]$options, $utf8)
            & $Compiler "/DStageDir=$stage" "/DPackVersion=$packVersion" "/DChineseMessages=$language" (Join-Path $repo 'installer.iss')
            if ($LASTEXITCODE -ne 0) { throw "Inno Setup exited with code $LASTEXITCODE." }
            $setup = Join-Path $stage 'Valheim-Modpack-Setup.exe'
            Add-SetupPayload $setup $payloadZip
            Copy-PackFile $setup (Join-Path $output 'Valheim-Modpack-Setup.exe')
            $manualZip = $payloadZip
            $defaultFiles = @($files | Where-Object { !$_.mod -or $defaults.ContainsKey($_.mod) })
            if ($defaultFiles.Count -ne $files.Count) {
                $manualZip = Join-Path $stage 'manual.zip'
                $manual = [IO.Compression.ZipFile]::Open($manualZip, 'Create')
                try {
                    foreach ($file in $defaultFiles) {
                        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($manual,
                            (Get-SafePath $payload $file.path), $file.path, 'Optimal')
                    }
                } finally { $manual.Dispose() }
            }
            Copy-PackFile $manualZip (Join-Path $output 'Valheim-Modpack-Manual.zip')
        }
        Copy-PackFile $manifestPath (Join-Path $output 'manifest.json')
    } finally {
        if ($zip) { $zip.Dispose() }
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

function Get-SteamRoot {
    foreach ($key in @('HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam')) {
        $steam = Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue
        foreach ($path in @($steam.SteamPath, $steam.InstallPath)) {
            if ($path -and [IO.Directory]::Exists($path)) { return $path }
        }
    }
}

function Find-Valheim {
    $steam = Get-SteamRoot
    if (!$steam) { return }
    $libraries = @($steam)
    $index = Join-Path $steam 'steamapps/libraryfolders.vdf'
    if ([IO.File]::Exists($index)) {
        foreach ($match in [regex]::Matches([IO.File]::ReadAllText($index), '(?m)^\s*"path"\s+"([^"]+)"')) {
            $libraries += $match.Groups[1].Value.Replace('\\', '\')
        }
    }
    foreach ($library in ($libraries | Select-Object -Unique)) {
        $apps = Join-Path $library 'steamapps'
        $name = 'Valheim'
        $acf = Join-Path $apps 'appmanifest_892970.acf'
        if ([IO.File]::Exists($acf)) {
            $match = [regex]::Match([IO.File]::ReadAllText($acf), '(?m)^\s*"installdir"\s+"([^"/\\]+)"')
            if ($match.Success) { $name = $match.Groups[1].Value }
        }
        $game = Get-SafePath $apps "common/$name"
        if ([IO.File]::Exists((Join-Path $game 'valheim.exe'))) { return [IO.Path]::GetFullPath($game) }
    }
}

function Assert-GameClosed {
    if (Get-Process -Name valheim, valheim_server -ErrorAction SilentlyContinue) {
        throw '请先关闭 Valheim，再运行安装或卸载程序。'
    }
}

function Get-PayloadPath([string]$Root, [string]$Relative) {
    if ($Relative -notmatch '^BepInEx/' -and $Relative -notin $loaderFiles -and $Relative -notin $upscalerFiles) {
        throw "安装清单包含无效路径：$Relative"
    }
    Get-SafePath $Root $Relative
}

function Assert-Space([string]$Path, [long]$Bytes) {
    $drive = New-Object IO.DriveInfo([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Path)))
    if ($drive.AvailableFreeSpace -lt $Bytes) { throw "磁盘空间不足：$Path" }
}

function Get-BackupFiles([string]$Root, [string]$Prefix) {
    if (![IO.Directory]::Exists($Root)) { return }
    foreach ($file in (Get-TreeFiles $Root)) {
        [pscustomobject]@{
            from = $file.FullName
            path = "$Prefix/" + $file.FullName.Substring($Root.Length + 1).Replace('\', '/')
            size = $file.Length
        }
    }
}

function Remove-InstallSnapshot([string]$Path, [string]$Data) {
    try {
        if (![IO.Directory]::Exists($Path)) { return }
        if ((Get-Item -LiteralPath $Path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "检测到符号链接或目录联接点：$Path"
        }
        Get-TreeFiles $Path | Out-Null
        Remove-Item -LiteralPath $Path -Recurse -Force
    } catch {
        Add-Content -LiteralPath (Join-Path $Data 'install.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value (
            "Backup cleanup failed: $Path. $($_.Exception.Message)")
    }
}

function Limit-InstallerBackups([string]$Root, [string]$Current, [string]$Data) {
    $log = Join-Path $Data 'install.log'
    try {
        # Older installers used the same folder names as manual in-game backups.
        $legacy = @{}
        foreach ($line in [IO.File]::ReadLines($log)) {
            if ($line.StartsWith('Backup: ')) {
                try { $legacy[[IO.Path]::GetFullPath($line.Substring(8))] = $true } catch { continue }
            }
        }
        $previous = Get-ChildItem -LiteralPath $Root -Directory -Force | Where-Object {
            $_.FullName -ne $Current -and !($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -and
                ($_.Name -match '^\d{8}-\d{6}-[0-9a-f]{8}-installer$' -or
                    ($_.Name -match '^\d{8}-\d{6}-[0-9a-f]{8}$' -and $legacy.ContainsKey($_.FullName)))
        } | Sort-Object { $_.Name.Substring(0, 15) }, LastWriteTimeUtc, Name -Descending
        $expired = @($previous | Select-Object -Skip ($installerBackupLimit - 1))
        if ($expired.Count) { Write-InstallProgress 'rotate' }
        foreach ($snapshot in $expired) {
            Remove-InstallSnapshot $snapshot.FullName $Data
        }
    } catch {
        Add-Content -LiteralPath $log -Encoding UTF8 -ErrorAction SilentlyContinue -Value (
            "Backup rotation failed: $($_.Exception.Message)")
    }
}

function Get-PreviousTree([string]$Game, $Transaction) {
    if ($Transaction.previousTree -notmatch '^bepinex-[a-f0-9]{32}$') {
        throw '旧 MOD 临时目录名称无效。'
    }
    Get-SafePath $Game ".valheim-modpack/$($Transaction.previousTree)"
}

function Complete-Modpack([string]$Game, $Transaction, [string]$Data) {
    if (!$Transaction.previousTree) { return }
    $savedTree = Get-PreviousTree $Game $Transaction
    Remove-InstallSnapshot $savedTree $Data
    if ([IO.Directory]::Exists($savedTree)) { throw "安装已完成，但旧 MOD 临时目录未能清理：$savedTree" }
}

function Restore-Modpack([string]$Game, $Transaction) {
    if (![IO.Directory]::Exists($Transaction.backup)) {
        throw "找不到回滚所需的文件：$($Transaction.backup)"
    }
    $failures = @()
    if ($Transaction.previousTree) {
        try {
            $savedTree = Get-PreviousTree $Game $Transaction
            if (![IO.Directory]::Exists($savedTree)) { throw "找不到旧 MOD 目录：$savedTree" }
            $liveTree = Get-SafePath $Game 'BepInEx'
            $failedTree = "$savedTree.failed"
            if ([IO.Directory]::Exists($liveTree)) { [IO.Directory]::Move($liveTree, $failedTree) }
            [IO.Directory]::Move($savedTree, $liveTree)
            Remove-InstallSnapshot $failedTree (Split-Path $Transaction.backup)
        } catch {
            $failures += $_.Exception.Message
        }
    }
    foreach ($relative in $Transaction.paths) {
        try {
            $dest = Get-SafePath $Game $relative
            $saved = Get-SafePath $Transaction.backup "game/$relative"
            if ([IO.File]::Exists($saved)) {
                if (![IO.File]::Exists($dest) -or (Get-Hash $saved) -ne (Get-Hash $dest)) {
                    Copy-PackFile $saved $dest
                }
            } else {
                [IO.File]::Delete($dest)
            }
        } catch {
            $failures += $_.Exception.Message
        }
    }
    if ($failures.Count) {
        throw ("部分文件恢复失败。备份位于 $($Transaction.backup)：" + ($failures -join '；'))
    }
    if ($Transaction.temporary) { Remove-InstallSnapshot $Transaction.backup (Split-Path $Transaction.backup) }
}

function Remove-EmptyPackDirectories([string]$Game, [string[]]$Removed, [string]$Data) {
    $directories = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($relative in $Removed) {
        $parent = [IO.Path]::GetDirectoryName($relative)
        while ($parent -and $directories.Add($parent)) {
            $parent = [IO.Path]::GetDirectoryName($parent)
        }
    }
    foreach ($relative in ($directories | Sort-Object Length -Descending)) {
        try {
            $directory = Get-SafePath $Game $relative
            if ([IO.Directory]::Exists($directory) -and ![IO.Directory]::GetFileSystemEntries($directory).Length) {
                [IO.Directory]::Delete($directory)
            }
        } catch {
            Add-Content -LiteralPath (Join-Path $Data 'install.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value (
                "Uninstall could not remove directory: $relative. $($_.Exception.Message)")
        }
    }
}

function Write-InstallProgress([string]$Stage, [int]$Percent = -1, [string]$Detail = '') {
    if (!$ReportProgress) { return }
    try { [IO.File]::WriteAllText((Join-Path $WorkDirectory 'progress.txt'), "$Stage|$Percent|$Detail") }
    catch [IO.IOException] { } # Progress output must not interrupt a backup or transaction.
}

function Write-CurrentVersion([string]$Work) {
    [IO.File]::WriteAllText((Join-Path $Work 'result.txt'), '已是当前版本', $utf8)
    Write-InstallProgress 'current' 100
}

function Open-SetupPayload([string]$Setup) {
    $source = [IO.File]::OpenRead($Setup)
    try {
        $footerSize = 8 + $setupPayloadMarker.Length
        if ($source.Length -le $footerSize) { throw '安装程序缺少整合包数据。' }
        $source.Position = $source.Length - $footerSize
        $reader = [IO.BinaryReader]::new($source, [Text.Encoding]::ASCII, $true)
        try {
            $length = $reader.ReadInt64()
            $marker = $reader.ReadBytes($setupPayloadMarker.Length)
        } finally { $reader.Dispose() }
        $end = $source.Length - $footerSize
        if ($length -le 0 -or $length -ge $end -or
            [Text.Encoding]::ASCII.GetString($marker) -cne [Text.Encoding]::ASCII.GetString($setupPayloadMarker)) {
            throw '安装程序的整合包数据无效，请重新下载安装程序。'
        }
        $map = [IO.MemoryMappedFiles.MemoryMappedFile]::CreateFromFile($source,
            [System.Management.Automation.Language.NullString]::Value, 0, 'Read', 'None', $true)
        try {
            $view = $map.CreateViewStream($end - $length, $length, 'Read')
            try {
                return [IO.Compression.ZipArchive]::new($view, 'Read')
            } catch {
                $view.Dispose()
                throw
            }
        } finally { $map.Dispose() }
    } finally { $source.Dispose() }
}

function Update-Game([bool]$Uninstall, [string]$Game, [string]$Work, [string]$Data) {
    if (!$Uninstall -and ![IO.File]::Exists((Join-Path $Game 'valheim.exe'))) {
        throw '请选择包含 valheim.exe 的游戏目录。'
    }
    Assert-GameClosed

    $clean = !$Uninstall -and $DestructiveInstallConfirmed
    $replaceTree = $false
    if ($clean) {
        $liveTree = Get-SafePath $Game 'BepInEx'
        if ([IO.File]::Exists($liveTree)) { throw "目录被文件占用：$liveTree" }
        $replaceTree = [IO.Directory]::Exists($liveTree)
    }
    $manifestPath = Get-SafePath $Game $installedManifest
    $old = $null
    $previous = @{}
    $previousConfigs = @{}
    if ($Uninstall) { Write-InstallProgress 'scan' 0 }
    if ([IO.File]::Exists($manifestPath)) {
        $old = Read-Json $manifestPath
        if (!$old.PSObject.Properties['owned']) { throw '已安装的整合包文件清单不完整。' }
        foreach ($relative in $old.owned) {
            $path = Get-PayloadPath $Game $relative
            if ($clean -and $relative -match '^BepInEx/') { continue }
            if ($relative -match $configPathPattern) { $previousConfigs[$relative] = $null }
            else { $previous[$relative] = $path }
        }
        foreach ($file in $old.files) {
            # A player may have replaced a shared runtime (e.g. dxgi.dll) with another mod's copy.
            if ($file.path -in $upscalerFiles -and $previous.ContainsKey($file.path) -and
                [IO.File]::Exists($previous[$file.path]) -and (Get-Hash $previous[$file.path]) -ne $file.sha256) {
                $previous.Remove($file.path)
            }
            if ($file.path -and $previousConfigs.ContainsKey($file.path) -and $file.sha256 -match '^[a-fA-F0-9]{64}$') {
                $previousConfigs[$file.path] = $file.sha256
                if ($Uninstall) { $previous[$file.path] = Get-PayloadPath $Game $file.path }
            }
        }
    } elseif ($Uninstall) {
        return
    }

    $pending = @{}
    $retained = @{}
    $manifest = $null
    [long]$size = 0
    if (!$Uninstall) {
        $payload = Join-Path $Work 'payload'
        Write-InstallProgress 'read' 0
        $zip = if ($SetupFile) { Open-SetupPayload $SetupFile }
        else { [IO.Compression.ZipFile]::OpenRead((Join-Path $Work 'valheim-payload.zip')) }
        try {
            $payloadManifest = Join-Path $Work 'manifest.json'
            $manifest = if ([IO.File]::Exists($payloadManifest)) { Read-Json $payloadManifest }
            else { (Get-ZipText $zip 'manifest.json') | ConvertFrom-Json }
            if ($manifest.mods -or $ModSelectionFile) {
                $selected = Get-InstallMods $manifest.mods $ModSelectionFile
                $manifest.files = @($manifest.files | Where-Object { !$_.mod -or $selected.ContainsKey($_.mod) })
                foreach ($mod in $manifest.mods) { $mod.enabled = $selected.ContainsKey($mod.name) }
            }
            $seen = @{}
            Write-InstallProgress 'scan' 0
            foreach ($file in $manifest.files) {
                $dest = Get-PayloadPath $Game $file.path
                $entry = $zip.GetEntry($file.path)
                if ($seen.ContainsKey($file.path) -or !$entry -or $entry.Length -ne $file.size -or
                    $file.sha256 -notmatch '^[a-fA-F0-9]{64}$') {
                    throw "安装文件清单校验失败：$($file.path)"
                }
                $seen[$file.path] = $true
                # Even byte-identical files must be staged for the new tree.
                $freshFile = $clean -and $file.path -match '^BepInEx/'
                if (!$freshFile -and $file.path -match $configPathPattern) {
                    if ([IO.Directory]::Exists($dest)) { continue }
                    if ([IO.File]::Exists($dest)) {
                        $currentHash = Get-Hash $dest
                        if ($currentHash -ne $previousConfigs[$file.path]) { continue }
                        if ($currentHash -eq $file.sha256) {
                            if ($previousConfigs.ContainsKey($file.path)) { $retained[$file.path] = $true }
                            continue
                        }
                    }
                } elseif (!$freshFile) {
                    if ([IO.Directory]::Exists($dest)) { throw "文件路径被已有目录占用：$($file.path)" }
                    if ([IO.File]::Exists($dest)) {
                        $existing = Get-Item -LiteralPath $dest -Force
                        if ($existing.Length -eq $file.size -and (Get-Hash $dest) -eq $file.sha256) {
                            if ($previous.ContainsKey($file.path)) { $retained[$file.path] = $true }
                            continue
                        }
                        if (!$previous.ContainsKey($file.path)) {
                            throw "发现整合包以外的同名文件，请先移走它再安装：$($file.path)"
                        }
                    }
                }
                $pending[$file.path] = $file
                $size += $file.size
            }

            if ($clean -and !($pending.Keys -match '^BepInEx/core/')) {
                throw '安装包缺少 BepInEx 核心文件，已停止破坏性安装。'
            }
            if ($pending.Count) { Assert-Space $Work ($size + 16MB) }
            [long]$stagedBytes = 0
            $stagedFiles = 0
            $reportedPercent = 0
            Write-InstallProgress 'extract' 0 "0 / $($pending.Count)"
            foreach ($entry in $zip.Entries) {
                $file = $pending[$entry.FullName]
                if (!$file) { continue }
                $src = Get-PayloadPath $payload $file.path
                Write-ZipEntry $entry $src -ExpectedHash $file.sha256
                $stagedFiles++
                $stagedBytes += $file.size
                $part = if ($size -gt 0) { $stagedBytes / $size } else { $stagedFiles / $pending.Count }
                $percent = [int][Math]::Floor(20 * $part)
                if ($percent -gt $reportedPercent -or $stagedFiles -eq $pending.Count) {
                    Write-InstallProgress 'extract' $percent "$stagedFiles / $($pending.Count)"
                    $reportedPercent = $percent
                }
            }
            Add-Content -LiteralPath (Join-Path $Data 'install.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value (
                "$(Get-Date -Format o) Payload staged: $stagedFiles files, $stagedBytes bytes, $($retained.Count) unchanged managed files.")
        } finally { $zip.Dispose() }
    }

    $removed = @($previous.Keys | Where-Object {
        !$pending.ContainsKey($_) -and !$retained.ContainsKey($_) -and [IO.File]::Exists($previous[$_])
    })
    $alreadyCurrent = !$Uninstall -and !$clean -and !$pending.Count -and !$removed.Count
    if ($alreadyCurrent -and $old) {
        $old.PSObject.Properties.Remove('owned')
        if ((ConvertTo-Json $old -Depth 15 -Compress) -ceq (ConvertTo-Json $manifest -Depth 15 -Compress)) {
            Write-CurrentVersion $Work
            return
        }
    }

    $affected = $removed + @($pending.Keys | Where-Object {
        $_ -notmatch $configPathPattern -and (!$replaceTree -or $_ -notmatch '^BepInEx/')
    }) + @($installedManifest)
    $temporaryOnly = !$Uninstall -and ($SkipBackup -or $alreadyCurrent)
    Write-InstallProgress 'scan' 20
    $backupFiles = @(
        if ($temporaryOnly) {
            $pathsToSave = $affected
            if (!$replaceTree) { $pathsToSave += @($pending.Keys | Where-Object { $_ -match $configPathPattern }) }
            else { Get-TreeFiles $liveTree | Out-Null }
        } else {
            $pathsToSave = $loaderFiles + $installedManifest + @($affected | Where-Object { $_ -in $upscalerFiles })
        }
        foreach ($relative in $pathsToSave) {
            $path = Get-SafePath $Game $relative
            if ([IO.File]::Exists($path)) {
                [pscustomobject]@{ from = $path; path = "game/$relative"; size = (Get-Item -LiteralPath $path -Force).Length }
            }
        }
        if (!$temporaryOnly) {
            Get-BackupFiles (Get-SafePath $Game 'BepInEx') 'game/BepInEx'
            $localSaves = Join-Path (Split-Path $Data -Parent) '../LocalLow/IronGate/Valheim'
            Get-BackupFiles ([IO.Path]::GetFullPath($localSaves)) 'saves/local'
            $steam = Get-SteamRoot
            if ($steam) {
                $userdata = Join-Path $steam 'userdata'
                if ([IO.Directory]::Exists($userdata)) {
                    foreach ($user in (Get-ChildItem -LiteralPath $userdata -Directory)) {
                        if ($user.Name -match '^\d+$') {
                            Get-BackupFiles (Get-SafePath $userdata "$($user.Name)/892970/remote") "saves/steam/$($user.Name)"
                        }
                    }
                }
            }
        }
    )
    [long]$backupSize = ($backupFiles | Measure-Object -Property size -Sum).Sum
    if ([IO.Path]::GetPathRoot($Game) -eq [IO.Path]::GetPathRoot($Data)) {
        Assert-Space $Game ($size + $backupSize + 16MB)
    } else {
        Assert-Space $Game ($size + 16MB)
        Assert-Space $Data ($backupSize + 16MB)
    }

    if ($temporaryOnly) {
        $backup = Get-SafePath $Data ('.rollback-' + [IO.Path]::GetFileName($Work))
        $staging = $backup
    } else {
        $backupRoot = Get-SafePath $Data 'Backups'
        $name = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0, 8) + '-installer'
        $backup = Get-SafePath $backupRoot $name
        $staging = Get-SafePath $backupRoot ('.pending-' + $name)
    }
    $backupCount = $backupFiles.Count
    $reportedPercent = 20
    $copiedFiles = 0
    [long]$copiedBytes = 0
    $backupStage = if ($temporaryOnly) { 'rollback' } else { 'backup' }
    try {
        [void][IO.Directory]::CreateDirectory($staging)
        if (!$alreadyCurrent) { Write-InstallProgress $backupStage $reportedPercent "0 / $backupCount" }
        foreach ($file in $backupFiles) {
            $largeFile = $ReportProgress -and $file.size -ge 64MB
            if ($largeFile -and !$temporaryOnly) { Write-InstallProgress 'backup-large' -1 "$copiedFiles / $backupCount" }
            Copy-PackFile $file.from (Get-SafePath $staging $file.path)
            if ($ReportProgress -and !$alreadyCurrent) {
                $copiedFiles++
                $copiedBytes += $file.size
                $part = if ($backupSize -gt 0) { $copiedBytes / $backupSize } else { $copiedFiles / $backupCount }
                $percent = 20 + [int][Math]::Floor(60 * $part)
                if ($largeFile -or $percent -gt $reportedPercent -or $copiedFiles -eq $backupCount) {
                    Write-InstallProgress $backupStage $percent "$copiedFiles / $backupCount"
                    $reportedPercent = $percent
                }
            }
        }
        Assert-GameClosed
        if (!$temporaryOnly) {
            [IO.Directory]::Move($staging, $backup)
            Add-Content -LiteralPath (Join-Path $Data 'install.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value "Backup: $backup"
            Limit-InstallerBackups $backupRoot $backup $Data
            Assert-GameClosed
        }
    } catch {
        Remove-InstallSnapshot $staging $Data
        throw
    }

    $transaction = [ordered]@{ backup = $backup; paths = @($affected | Sort-Object -Unique); temporary = $temporaryOnly }
    if ($replaceTree) {
        # Keep the complete original on the same volume until Inno Setup reaches ssDone.
        $transaction.previousTree = 'bepinex-' + [guid]::NewGuid().ToString('N')
        $savedTree = Get-PreviousTree $Game $transaction
    }
    $transactionPath = Join-Path $Work 'transaction.json'
    $recordedCount = $transaction.paths.Count
    try { Save-Json $transactionPath $transaction }
    catch {
        if ($temporaryOnly) { Remove-InstallSnapshot $backup $Data }
        throw
    }
    $owned = New-Object 'System.Collections.Generic.List[string]'
    $deleted = New-Object 'System.Collections.Generic.List[string]'
    foreach ($relative in $retained.Keys) { $owned.Add($relative) }
    $treeMoved = $false
    try {
        if ($replaceTree) {
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($savedTree))
            [IO.Directory]::Move($liveTree, $savedTree)
            $treeMoved = $true
        }
        $reportedPercent = 80
        $processedFiles = 0
        Write-InstallProgress 'deploy' $reportedPercent "0 / $($pending.Count)"
        foreach ($relative in $pending.Keys) {
            if ($ReportProgress) {
                $percent = 80 + [int][Math]::Floor(18 * $processedFiles / $pending.Count)
                if ($percent -gt $reportedPercent) {
                    Write-InstallProgress 'deploy' $percent "$processedFiles / $($pending.Count)"
                    $reportedPercent = $percent
                }
                $processedFiles++
            }
            $file = $pending[$relative]
            $dest = Get-PayloadPath $Game $relative
            $src = Get-PayloadPath $payload $relative
            if ($clean -and $relative -match '^BepInEx/') {
                if ([IO.File]::Exists($dest)) { throw "重建期间出现同名文件：$dest" }
                Copy-PackFile $src $dest
                if (!$replaceTree -and $relative -match $configPathPattern) { $transaction.paths += $relative }
            } elseif ($relative -match $configPathPattern) {
                if ([IO.Directory]::Exists($dest)) { continue }
                if ([IO.File]::Exists($dest)) {
                    $currentHash = Get-Hash $dest
                    $saved = Get-SafePath $backup "game/$relative"
                    if (![IO.File]::Exists($saved) -or (Get-Hash $saved) -ne $currentHash) { continue }
                    if ($currentHash -ne $previousConfigs[$relative]) { continue }
                    if ($file.sha256 -eq $currentHash) {
                        $owned.Add($relative)
                        continue
                    }
                    $transaction.paths += $relative
                    Copy-PackFile $src $dest
                } else {
                    if (!(Copy-MissingConfig $src $dest)) { continue }
                    $transaction.paths += $relative
                }
            } else {
                Copy-PackFile $src $dest
            }
            if ((Get-Hash $dest) -ne $file.sha256) { throw "写入后校验失败：$relative" }
            $owned.Add($relative)
        }
        if ($Uninstall) {
            $checked = 0
            Write-InstallProgress 'remove' 80 "0 / $($removed.Count)"
            foreach ($relative in $removed) {
                $checked++
                $percent = 80 + [int][Math]::Floor(18 * $checked / $removed.Count)
                if ($percent -gt $reportedPercent) {
                    Write-InstallProgress 'remove' $percent "$checked / $($removed.Count)"
                    $reportedPercent = $percent
                }
                $path = Get-PayloadPath $Game $relative
                if (![IO.File]::Exists($path)) { continue }
                if ($previousConfigs.ContainsKey($relative)) {
                    $expected = $previousConfigs[$relative]
                    $saved = Get-SafePath $backup "game/$relative"
                    if (![IO.File]::Exists($saved) -or (Get-Hash $saved) -ne $expected -or (Get-Hash $path) -ne $expected) {
                        Add-Content -LiteralPath (Join-Path $Data 'install.log') -Encoding UTF8 -ErrorAction SilentlyContinue -Value (
                            "Uninstall kept modified configuration: $relative")
                        continue
                    }
                }
                [IO.File]::Delete($path)
                $deleted.Add($relative)
            }
            [IO.File]::Delete($manifestPath)
        } else {
            Write-InstallProgress 'finish' 98
            foreach ($relative in $removed) { [IO.File]::Delete($previous[$relative]) }
            if ($transaction.paths.Count -gt $recordedCount) { Save-Json $transactionPath $transaction }
            $manifest | Add-Member -NotePropertyName owned -NotePropertyValue @($owned | Sort-Object)
            Save-Json $manifestPath $manifest
        }
        if ($alreadyCurrent) { Write-CurrentVersion $Work }
    } catch {
        if ($Uninstall) { $transaction.paths = $deleted.ToArray() }
        if ($replaceTree -and !$treeMoved) { $transaction.Remove('previousTree') }
        Restore-Modpack $Game $transaction
        throw
    }
    if ($Uninstall) {
        Write-InstallProgress 'finish' 98
        Remove-EmptyPackDirectories $Game $deleted.ToArray() $Data
    }
    if (!$alreadyCurrent) { Write-InstallProgress 'finish' 100 }
}

if ($Mode -eq 'Build') {
    Build-Modpack
} elseif ($Mode -eq 'BuildMod') {
    Build-ModArchive $Project
} else {
    $result = Join-Path $WorkDirectory 'result.txt'
    try {
        if ($Mode -eq 'Detect') {
            [IO.File]::WriteAllText($result, [string](Find-Valheim), $utf8)
        } else {
            $data = Get-SafePath ([Environment]::GetFolderPath('LocalApplicationData')) 'Valheim-Modpack'
            [void][IO.Directory]::CreateDirectory($data)
            $log = Join-Path $data 'install.log'
            Add-Content -LiteralPath $log -Encoding UTF8 -Value "$(Get-Date -Format o) $Mode $GameDirectory"
            $game = [IO.Path]::GetFullPath($GameDirectory)
            if ($Mode -eq 'Rollback') {
                Restore-Modpack $game (Read-Json (Join-Path $WorkDirectory 'transaction.json'))
            } elseif ($Mode -eq 'Finalize') {
                Complete-Modpack $game (Read-Json (Join-Path $WorkDirectory 'transaction.json')) $data
            } else {
                Update-Game ($Mode -eq 'Uninstall') $game $WorkDirectory $data
            }
            Add-Content -LiteralPath $log -Encoding UTF8 -Value "$Mode OK" -ErrorAction SilentlyContinue
        }
    } catch {
        $message = $_.Exception.Message
        [IO.File]::WriteAllText($result, $message, $utf8)
        if ($log) { Add-Content -LiteralPath $log -Encoding UTF8 -Value "$Mode ERROR $message" }
        exit 1
    }
}
