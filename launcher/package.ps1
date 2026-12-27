param([string]$OutputFile = "$PSScriptRoot\..\..\AstraWallpaper-v1.3-Windows-x64.zip")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path $PSScriptRoot
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile)
if (Test-Path -LiteralPath $target) { throw "File already exists: $target" }

# Only ship reviewed assets. Never copy the live settings or a whole user directory.
$files = @(
    'GUIDE.md'
    'LICENSE'
    'NOTICE.md'
    'assets/characters/Astra-Twinkle.png'
    'assets/icons/Astra-Orion.ico'
    'assets/icons/Twinkle-Knot.ico'
    'assets/skies/Dawn.png'
    'assets/skies/Night.png'
    'core/cdp.mjs'
    'core/context.mjs'
    'core/gauge.css'
    'core/gauge.mjs'
    'core/launcher.mjs'
    'core/limits.mjs'
    'core/wallpaper.css'
    'core/wallpaper.mjs'
    'runtime/node.exe'
    'runtime/LICENSE.txt'
    'wallpapers/Astra Select/Echoes of Starlight.png'
    'wallpapers/Astra Select/Afterglow.jpg'
    'wallpapers/Astra Select/Starfall.jpg'
    'wallpapers/Astra Select/Stillwater.jpg'
    'wallpapers/Astra Select/Sunbeam.jpg'
)
$defaults = [ordered]@{
    enabled = $true
    image = 'Astra Select/Echoes of Starlight.png'
    opacity = 1
    chatTransparency = 1
    showUsage = $true
}
foreach ($name in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $root $name) -PathType Leaf)) { throw "Missing: $name" }
}

# Build beside the destination so the running copy is never overwritten.
$temp = Join-Path (Split-Path $target) ('aw-build-' + [guid]::NewGuid().ToString('N'))
$exe = "$temp.exe"
$partial = "$temp.zip"
try {
    & "$PSScriptRoot\build.ps1" -OutputFile $exe
    $archive = [IO.Compression.ZipFile]::Open($partial, 'Create')
    try {
        $prefix = 'Astra Wallpaper/'
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $exe, $prefix+'AstraWallpaper.exe') | Out-Null
        foreach ($name in $files) {
            $entry = if ($name -eq 'GUIDE.md') { 'README.md' } else { $name }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $root $name), $prefix+$entry) | Out-Null
        }
        $stream = $archive.CreateEntry($prefix+'config.json').Open()
        try {
            $bytes = [Text.Encoding]::UTF8.GetBytes(($defaults | ConvertTo-Json -Compress))
            $stream.Write($bytes,0,$bytes.Length)
        } finally { $stream.Dispose() }
    } finally { $archive.Dispose() }
    [IO.File]::Move($partial, $target)
    Get-Item -LiteralPath $target
} finally {
    foreach ($path in $exe,$partial) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
    }
}

