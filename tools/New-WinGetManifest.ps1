param([Parameter(Mandatory)][string]$Version,[Parameter(Mandatory)][string]$Setup,[Parameter(Mandatory)][string]$Arm64Setup,[Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a stable three-part version.' }
if (!(Test-Path -LiteralPath $Setup -PathType Leaf)) { throw 'A real setup file is required.' }
$hash=(Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash
if (!(Test-Path -LiteralPath $Arm64Setup -PathType Leaf)) { throw 'A real ARM64 setup file is required.' }
$arm64Hash=(Get-FileHash -LiteralPath $Arm64Setup -Algorithm SHA256).Hash
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$base="BillyNabil.NabyScape"
@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.1.28.0.schema.json

PackageIdentifier: $base
PackageVersion: $Version
Platform:
- Windows.Desktop
MinimumOSVersion: 10.0.19041.0
InstallerType: exe
Scope: user
InstallModes:
- interactive
- silent
- silentWithProgress
InstallerSwitches:
  Silent: --install --silent
  SilentWithProgress: --install --silent
UpgradeBehavior: install
ProductCode: NabyScape
AppsAndFeaturesEntries:
- DisplayName: NabyScape
  Publisher: NabyScape
  ProductCode: NabyScape
Installers:
- Architecture: x64
  InstallerUrl: https://github.com/BillyNabil/nabyscape/releases/download/v$Version/NabyScape-win-x64-Setup.exe
  InstallerSha256: $hash
- Architecture: arm64
  InstallerUrl: https://github.com/BillyNabil/nabyscape/releases/download/v$Version/NabyScape-win-arm64-Setup.exe
  InstallerSha256: $arm64Hash
ManifestType: installer
ManifestVersion: 1.28.0
"@ | Set-Content -LiteralPath (Join-Path $OutputDirectory "$base.installer.yaml") -Encoding utf8
@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.1.28.0.schema.json

PackageIdentifier: $base
PackageVersion: $Version
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.28.0
"@ | Set-Content -LiteralPath (Join-Path $OutputDirectory "$base.yaml") -Encoding utf8
@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.1.28.0.schema.json

PackageIdentifier: $base
PackageVersion: $Version
PackageLocale: en-US
Publisher: BillyNabil
PublisherUrl: https://github.com/BillyNabil
PublisherSupportUrl: https://github.com/BillyNabil/nabyscape/issues
PrivacyUrl: https://github.com/BillyNabil/nabyscape/blob/main/docs/guide.md#compatibility-and-privacy
Author: BillyNabil
PackageName: NabyScape
PackageUrl: https://nabyscape.vercel.app/
License: MIT
LicenseUrl: https://github.com/BillyNabil/nabyscape/blob/main/LICENSE
Copyright: Copyright (c) 2026 BillyNabil
ShortDescription: A customizable Windows desktop island for music, focus, live lyrics and your own AI companion.
Description: |-
  NabyScape brings music controls, everyday tools and an optional AI companion into one configurable island at the top of your screen.
  - Music controls with live synced lyrics and a cover-inspired glow
  - Focus timers, work and break sessions, and a stopwatch
  - Notes, tasks, clipboard history, a file shelf, calendar and weather
  - Naby, an optional AI companion with chat and voice (bring your own provider or local model)
  - Dark, Light or Follow Windows themes, in six interface languages
Moniker: nabyscape
Tags:
- ai-assistant
- desktop-customization
- dynamic-island
- focus-timer
- lyrics
- media-controls
- music
- notch
- productivity
- windows-11
ReleaseNotesUrl: https://github.com/BillyNabil/nabyscape/releases/tag/v$Version
ManifestType: defaultLocale
ManifestVersion: 1.28.0
"@ | Set-Content -LiteralPath (Join-Path $OutputDirectory "$base.locale.en-US.yaml") -Encoding utf8
# Generator invariant checks run without installing or reaching the network.
$installer=Get-Content -LiteralPath (Join-Path $OutputDirectory "$base.installer.yaml") -Raw
foreach($required in @("InstallerSha256: $hash",'Scope: user','Silent: --install --silent','SilentWithProgress: --install --silent','ProductCode: NabyScape',"/v$Version/NabyScape-win-x64-Setup.exe",'Architecture: x64')) { if (!$installer.Contains($required)) { throw "Manifest invariant missing: $required" } }
foreach($required in @("InstallerSha256: $arm64Hash", "/v$Version/NabyScape-win-arm64-Setup.exe",'Architecture: arm64')) { if (!$installer.Contains($required)) { throw "Manifest invariant missing: $required" } }
$locale=Get-Content -LiteralPath (Join-Path $OutputDirectory "$base.locale.en-US.yaml") -Raw
if (!$locale.Contains('PrivacyUrl: https://github.com/BillyNabil/nabyscape/blob/main/docs/guide.md#compatibility-and-privacy')) { throw 'Missing WinGet privacy link.' }
