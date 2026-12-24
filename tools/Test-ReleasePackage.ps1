param([Parameter(Mandatory)][string]$OutputDirectory,[switch]$ValidateWinGet)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($OutputDirectory)
$expected=@('OpenScape-win-x64-Setup.exe','OpenScape-win-x64-Portable.zip','OpenScape-win-arm64-Setup.exe','OpenScape-win-arm64-Portable.zip','OpenScape-Notices.zip')
$lines=@(Get-Content -LiteralPath (Join-Path $root 'SHA256SUMS'))
if ($lines.Count -ne $expected.Count) { throw 'Unexpected checksum entries.' }
foreach($name in $expected) {
    $matching=@($lines | Where-Object { $_ -match ('^[a-f0-9]{64}  '+[regex]::Escape($name)+'$') })
    if ($matching.Count -ne 1) { throw "Invalid checksum entry for $name" }
    $actual=(Get-FileHash -LiteralPath (Join-Path $root $name) -Algorithm SHA256).Hash
    if ($actual -ne $matching[0].Substring(0,64)) { throw "Checksum mismatch for $name" }
}
Write-Output 'PASS all five release asset SHA-256 hashes independently recomputed'
function Read-PeMachine([IO.Stream]$Stream) {
    $reader=[IO.BinaryReader]::new($Stream,[Text.Encoding]::UTF8,$true)
    try {
        if ($Stream.Length -lt 64 -or $reader.ReadUInt16() -ne 0x5A4D) { throw 'Invalid executable header.' }
        $Stream.Position=0x3C
        $offset=$reader.ReadInt32()
        if ($offset -lt 64 -or $offset -gt $Stream.Length-6) { throw 'Invalid PE header offset.' }
        $Stream.Position=$offset
        if ($reader.ReadUInt32() -ne 0x4550) { throw 'Missing PE signature.' }
        return $reader.ReadUInt16()
    } finally { $reader.Dispose() }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$manifest=Get-Content -LiteralPath (Join-Path $root 'winget/BillyNabil.OpenScape.installer.yaml') -Raw
$locale=Get-Content -LiteralPath (Join-Path $root 'winget/BillyNabil.OpenScape.locale.en-US.yaml') -Raw
if ($locale -notmatch '(?m)^PrivacyUrl: https://github[.]com/rc9b8hcntp-svg/openscape/blob/main/docs/guide[.]md#compatibility-and-privacy\r?$') { throw 'WinGet must include the product privacy information.' }
if ($manifest -notmatch '(?m)^  Silent: --install --silent\r?$' -or $manifest -notmatch '(?m)^  SilentWithProgress: --install --silent\r?$') { throw 'WinGet must explicitly select installer mode.' }
foreach($architecture in @('x64','arm64')) {
    $rid="win-$architecture"
    $machine=if($architecture -eq 'arm64'){0xAA64}else{0x8664}
    $setupPath=Join-Path $root "OpenScape-$rid-Setup.exe"
    $stream=[IO.File]::OpenRead($setupPath)
    try { if ((Read-PeMachine $stream) -ne $machine) { throw "Wrong setup architecture for $rid." } } finally { $stream.Dispose() }
    $setupHash=(Get-FileHash -LiteralPath $setupPath -Algorithm SHA256).Hash
    $pattern='(?ms)^- Architecture: '+$architecture+'\r?\n  InstallerUrl: [^\r\n]+/OpenScape-'+$rid+'-Setup\.exe\r?\n  InstallerSha256: '+$setupHash+'\r?$'
    if ($manifest -notmatch $pattern) { throw "WinGet architecture, URL or hash differs for $rid." }
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $root "OpenScape-$rid-Portable.zip"))
    try {
        $entry=$zip.GetEntry('OpenScape.exe')
        if (!$entry) { throw "Portable archive has no executable: $rid." }
        $memory=[IO.MemoryStream]::new()
        $content=$entry.Open()
        try {
            $content.CopyTo($memory);$memory.Position=0
            if ((Read-PeMachine $memory) -ne $machine) { throw "Wrong portable architecture for $rid." }
            $memory.Position=0;$sha=[Security.Cryptography.SHA256]::Create()
            try { $portableHash=[BitConverter]::ToString($sha.ComputeHash($memory)).Replace('-','') } finally { $sha.Dispose() }
            if ($portableHash -ne $setupHash) { throw "Setup and portable executable differ for $rid." }
        } finally { $content.Dispose();$memory.Dispose() }
    } finally { $zip.Dispose() }
    Write-Output "PASS $rid setup/portable PE architecture, executable identity and WinGet metadata"
}
foreach($name in @('OpenScape-win-x64-Portable.zip','OpenScape-win-arm64-Portable.zip','OpenScape-Notices.zip')) {
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $root $name))
    try {
        foreach($notice in @('LICENSE','LUCIDE-LICENSE.txt','FLUENT-SYSTEM-ICONS-LICENSE.txt','MANROPE-OFL.txt','NAudio-LICENSE.txt','System.Speech-LICENSE.txt','DOTNET-LICENSE.txt','DOTNET-ThirdPartyNotices.txt','ROMAJI-ThirdPartyNotices.txt','LYRICS-LANGUAGE-LICENSE.txt')) { if (!$zip.GetEntry($notice)) { throw "Missing $notice in $name" } }
        Write-Output "PASS $name contents and all ten notices"
    } finally { $zip.Dispose() }
}
if ($ValidateWinGet) { winget validate --manifest (Join-Path $root 'winget') --disable-interactivity; if ($LASTEXITCODE -ne 0) { throw 'WinGet validation failed.' } }
