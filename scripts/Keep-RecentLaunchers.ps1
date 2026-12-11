param(
    [Parameter(Mandatory)][string]$PublishedExe
)

$ErrorActionPreference = 'Stop'
$root = (Get-Item (Join-Path $PSScriptRoot '..')).FullName
$published = (Get-Item -LiteralPath $PublishedExe).FullName
$lockPath = Join-Path $root 'obj\rncs-retention.lock'
$deadline = [DateTime]::UtcNow.AddSeconds(30)
while ($true) {
    try {
        $lock = [IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None')
        break
    } catch [IO.IOException] {
        if ([DateTime]::UtcNow -ge $deadline) { throw }
        Start-Sleep -Milliseconds 200
    }
}

function Get-PayloadHash([IO.FileInfo]$file) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $stream = $file.OpenRead()
    try { [BitConverter]::ToString($sha.ComputeHash($stream)) }
    finally { $stream.Dispose(); $sha.Dispose() }
}

# Inspect the whole candidate before deleting anything. Unknown content keeps the
# directory intact (profiles, screenshots, archives or standalone test tools).
function Clear-RetiredOutput([IO.DirectoryInfo]$directory, [string]$outputRoot) {
    $prefix = $outputRoot.TrimEnd('\') + '\'
    if (!$directory.FullName.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw $directory.FullName }
    if ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint) { return }
    $entries = @($directory.EnumerateFileSystemInfos())
    if (@($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count) { return }
    if (Test-Path -LiteralPath (Join-Path $directory.FullName 'RncsProject.exe')) { return }

    if (!$entries.Count) { return }
    $files = @($entries | Where-Object { $_ -is [IO.FileInfo] })
    $children = @($entries | Where-Object { $_ -is [IO.DirectoryInfo] })
    $knownNames = @('RncsProject.dll','RncsProject.pdb','RncsProject.deps.json',
        'RncsProject.runtimeconfig.json','RncsProject.runtimeconfig.dev.json','startup-error.log')
    $isOutput = @($files | Where-Object { $_.Name -in $knownNames -and $_.Name -ne 'startup-error.log' }).Count -gt 0
    $hasRuntime = $isOutput -and (Test-Path -LiteralPath (Join-Path $directory.FullName 'coreclr.dll'))
    if ($hasRuntime) {
        # Only allow names and satellite paths actually present in installed .NET runtimes.
        $assets = @{}
        if (Get-ChildItem (Join-Path $env:ProgramFiles 'dotnet\host\fxr') -Filter 'hostfxr.dll' -File -Recurse -ErrorAction SilentlyContinue) {
            $assets['hostfxr.dll'] = $true
        }
        foreach ($framework in 'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App') {
            $shared = Join-Path (Join-Path $env:ProgramFiles 'dotnet\shared') $framework
            if (!(Test-Path -LiteralPath $shared)) { continue }
            foreach ($version in (Get-ChildItem -LiteralPath $shared -Directory)) {
                foreach ($asset in (Get-ChildItem -LiteralPath $version.FullName -Recurse -File)) {
                    $assets[$asset.FullName.Substring($version.FullName.Length + 1)] = $true
                }
            }
        }
        foreach ($entry in $files) {
            if ($entry.Name -notin $knownNames -and !$assets.ContainsKey($entry.Name)) { return }
        }
        foreach ($child in $children) {
            if ($child.Name -eq 'publish') { continue }
            foreach ($asset in $child.EnumerateFileSystemInfos()) {
                if ($asset -isnot [IO.FileInfo] -or ($asset.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
                    !$assets.ContainsKey($asset.FullName.Substring($directory.FullName.Length + 1))) { return }
            }
        }
    } elseif (@($files | Where-Object { $_.Name -notin $knownNames }).Count) {
        return
    }

    foreach ($child in $children) {
        if ($hasRuntime -and $child.Name -ne 'publish') {
            foreach ($asset in $child.EnumerateFiles()) { Remove-Item -LiteralPath $asset.FullName -ErrorAction Stop }
            $child.Delete()
        } else {
            Clear-RetiredOutput $child $outputRoot
        }
    }
    if (@($directory.EnumerateDirectories()).Count) { return }
    if (!$isOutput -and $files.Count) { return }
    foreach ($file in $files) { Remove-Item -LiteralPath $file.FullName -ErrorAction Stop }
    $directory.Delete() # Non-recursive: a new or unrecognised file prevents removal.
    Write-Output ("Dossier retire : {0}" -f $directory.FullName)
}
function Find-Launchers([IO.DirectoryInfo]$folder) {
    if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { return }
    foreach ($entry in $folder.EnumerateFileSystemInfos()) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        if ($entry -is [IO.DirectoryInfo]) {
            Find-Launchers $entry
        } elseif ($entry.Name -ieq 'RncsProject.exe') {
            $entry
        }
    }
}

try {
    $folders = @('publish', 'bin', 'dist', 'distribution', 'obj\VisualQAReports', 'obj\VisualQA', 'tests\RegressionTests\bin')
    $records = @(foreach ($name in $folders) {
        $path = Join-Path $root $name
        if (!(Test-Path -LiteralPath $path -PathType Container)) { continue }
        foreach ($exe in (Find-Launchers (Get-Item -LiteralPath $path))) {
            $dll = Join-Path $exe.DirectoryName 'RncsProject.dll'
            $payload = if (Test-Path -LiteralPath $dll -PathType Leaf) { Get-Item -LiteralPath $dll } else { $exe }
            $priority = if ($exe.FullName -ieq $published) { 0 } elseif ($name -in 'publish','dist','distribution') { 1 } else { 2 }
            [pscustomobject]@{
                Path = $exe.FullName
                Hash = (Get-PayloadHash $payload)
                Built = $payload.LastWriteTimeUtc
                Priority = $priority
            }
        }
    })
    if ($published -notin $records.Path) {
        Write-Warning 'Publication hors des dossiers geres. Nettoyage ignore.'
        return
    }
    $generations = foreach ($group in ($records | Group-Object Hash)) {
        $group.Group | Sort-Object Priority, @{Expression='Built';Descending=$true}, Path | Select-Object -First 1
    }
    $keep = @($generations | Sort-Object @{Expression='Built';Descending=$true}, Priority, Path | Select-Object -First 3)
    foreach ($record in $records) {
        if ($record.Path -in $keep.Path) { continue }
        Remove-Item -LiteralPath $record.Path -ErrorAction Stop
        Write-Output ("Retire : {0} ({1:u})" -f $record.Path,$record.Built)
    }
    foreach ($name in 'publish','bin','dist','distribution') {
        $base = Join-Path $root $name
        if (!(Test-Path -LiteralPath $base -PathType Container)) { continue }
        $baseInfo = Get-Item -LiteralPath $base
        if ($baseInfo.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        foreach ($directory in $baseInfo.EnumerateDirectories()) {
            if (@($keep | Where-Object { $_.Path.StartsWith($directory.FullName + '\', [StringComparison]::OrdinalIgnoreCase) }).Count) { continue }
            Clear-RetiredOutput $directory $baseInfo.FullName
        }
    }
    foreach ($record in $keep) { Write-Output ("Conserve : {0} ({1:u})" -f $record.Path,$record.Built) }
} finally {
    $lock.Dispose()
}
