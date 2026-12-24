# OpenScape user and developer guide

[Website](https://github.com/rc9b8hcntp-svg/openscape) · [Searchable user guide](https://github.com/rc9b8hcntp-svg/openscape/blob/main/docs/guide.md) · [Interactive island preview](https://github.com/rc9b8hcntp-svg/openscape#readme)

[**Download 2.27.0 for Windows**](https://github.com/rc9b8hcntp-svg/openscape/releases/latest) · [Release notes](releases/v2.27.0.md). The video shows the v2.10 app with sample content.

New installations use the **Daily Notch** layout: 400 × 41 closed island, 526 px panel, 447 × 207 hover, 400 ms motion and dot navigation. The selected daily preferences use a solid black surface, Spectrum waveform, Smoother motion performance, a 2 px tucked edge, and music-only cover-blend ambience at 20%. Idle and None still suppress ambience. [Full recommended preferences](presets/default-preferences.json) · [Portable layout preset](presets/default-layout.json). Existing settings are never replaced on upgrade; explicit preference reset uses this default while preserving personal content, startup and clipboard consent.

## Changes on main after 2.27.0

These desktop changes are available when you [build from source](#build-from-source). They are separate from the 2.27.0 downloads.

- **Show & hide → Automatic tucking** has a switch to hide the dock completely during fullscreen games and videos on its display. This disables edge hover until fullscreen ends. Normal tucking is still available.
- **Clipboard** can clear unpinned items each time OpenScape starts or after 1 hour, 24 hours, 7 days or 30 days. Both options start off. Age is measured from the latest copy. Existing items are included. The app checks at startup and about once per minute while running. Pinned entries survive automatic cleanup. Turning off clipboard history clears everything in the app history, including pins.
- **Music & sound → Lyrics** can [look for local lyrics first](#local-lyrics-on-main). Turn on **Use local lyrics only** to keep the lyric search offline.
- **Music & sound → Lyrics** includes **Search all languages automatically**. Turn this on for Indonesian, Spanish or other languages. The default language filter still protects users who prefer the original three languages. Automatic matching can retry LRCLIB with normalized credits and accented titles. A matching translation can still be chosen when a catalogue returns several editions.
- Use the mixer button beside the expanded player volume control. The Apps list starts on the current Windows multimedia output. Select **show all** to see sessions on other devices. Playback controls refresh cover art even when the player sends a new image after the track title.
- Continue rolling the wheel to move through open or preview widgets. A brief cooldown spaces out changes. Text editors and scrollable lists keep their own vertical scrolling.
- **Naby AI → Voice → External server** accepts an optional listening language. Use auto to leave language detection to the server, or enter a code such as `id` or `es-ES`. Editable URLs remain local. [Direct cloud speech](assistant.md#direct-cloud-speech-on-main) supports Groq, OpenAI or ElevenLabs transcription and ElevenLabs speech with separate keys and confirmation.
- **Naby AI → Voice → Wake word** can return to the wake listener after one spoken reply. Continuous listening remains the default for wake sessions. Thresholds below 55% carry a false activation warning.

## First-time setup

New profiles get a short guide to dock position and everyday widgets. AI setup is optional. **Recommended** is selected initially and keeps the complete daily setup; choosing Music, Productivity or AI intentionally changes the widget selection. **Skip setup** also keeps the current defaults; **Settings > General > Open setup guide** reopens the guide. Upgrades keep existing preferences.

In the compact media panel, open **Media source** and choose **None** to show idle, focus or timer activity without the current music session. Playback continues in the other app. Choose **Auto** to follow the Windows media source again, or select an app directly. This choice lasts until OpenScape exits.

New profiles check for updates automatically. Automatic downloads start off. Installation waits for **Install and restart**. Existing update preferences are preserved; both switches are available in **Settings > General > Updates**.

## Find your setup

Press **Ctrl+F** in Settings to search. **Position & size → Move & resize** has a draggable screen map, numeric coordinates, percentage sliders and a Center action. Left / Right placement uses vertical alignment; top and bottom use horizontal alignment. Pixels are Windows layout pixels (DIPs); the screen's scaling is shown.

**Position & size → Closed island → Closed width** sets the notch bar width (180–600 px; search "notch width"), or drag a lower corner of the closed island while move and resize handles are on. **Clock position** places the closed-dock time: Automatic (the original layout: left with the date while idle, right beside activity), Left, Center or Right. Center keeps the time in the middle while the dock is idle; music, lyrics, timers, voice and notices use the middle while active, so the time moves to the right until they end. Choose **Closed media display → None** to keep it centered while music plays. The Clock widget must be on.

In **Widgets & tools**, drag a grip to reorder. Alt+Up / Alt+Down works from the keyboard. Hover includes every active widget in that order by default. Turn off **Show all active widgets in hover** to use a separate hover order. With **Screen → Follow cursor**, the dock slides after the pointer settles on another display; **Reduce motion** disables the slide.

**Ambience** has its own category. The closed dock can have ambience too; tucked always stays black. **Weather** lets you search a city and choose Celsius or Fahrenheit. The widget keeps its forecast and metrics together in a compact card.

## Get OpenScape

1. Open the [latest release](https://github.com/rc9b8hcntp-svg/openscape/releases/latest). No GitHub account is needed to download.
2. Choose **x64** for Intel or AMD, or **ARM64** for Windows on ARM. Download the matching Setup executable and run it for your Windows user.
3. Prefer portable use? Download the matching **Portable.zip**, extract it, and run **OpenScape.exe**.

Each release includes **SHA256SUMS** for verifying the downloads. For development builds, use the [Windows build workflow](https://github.com/rc9b8hcntp-svg/openscape/actions/workflows/windows.yml); downloading its artifacts requires a GitHub account.

Packages support Windows 10 build 19041 or later and Windows 11 on x64 or ARM64. Managed native speech packs require an x64 process with AVX2 and FMA. The self-contained build includes the .NET runtime; you do not need an SDK to run it. The current installer is unsigned. Portable use still stores preferences in your Windows user profile.

Open Settings from the island or tray. Changes save automatically. Starting with Windows is selected in new setup by default and can be unchecked in the installer; closing Settings keeps the app running. Choose **Quit** from the tray to exit.

## Music and lyrics

Select a music session in the Music panel, then use the lyrics icon beside playback, or enable **Settings → Music & sound → Lyrics → Show synced lyrics in the media panel**. Spotify, YouTube Music and Apple Music sessions can use the same metadata lookup when the player exposes a title, artist and playback timeline. Lyrics appear to the right when there is enough room; the panel returns to its saved width when you hide them. Smaller working areas use a stacked layout.

Choose Slide, Focus or Karaoke and adjust timing by up to ten seconds in either direction. Automatic lookup sends the track title, artist and duration to LRCLIB; no music-service login or API key is needed. Availability varies by track and service. Use Retry or import a local `.lrc` file for the current track. Local imports and cached lyrics are memory-only and are released when the last visible lyrics view closes. In 2.27.0, Karaoke follows line timing. On main, Karaoke also follows word and syllable timestamps from timed TTML spans, enhanced LRC, QQ lyrics and compatible JSON word arrays. It keeps the line sweep when word timing is unavailable or the text has been converted to Romaji. Reduce Motion shows the full line.

**Settings → Audio → Visualizer** offers Frequency spectrum, Amplitude history and sensitivity. Frequency spectrum measures the matching Windows output, so other apps on the same device can contribute. Amplitude history uses the selected app's level. Audio is processed in memory, and sampling stops when no visible waveform needs it.

## Panels, scrolling and placement

Enable and reorder each tool under **Settings → Content → Enabled widgets & order**. Main panels and hover pages have independent choices. Select minimal dots in **Settings → Appearance → Text and navigation** if preferred.

- Wheel over panel navigation to change slides. Ctrl+Tab also switches panels.
- Scroll inside Clipboard to browse its history without moving the heading or navigation. The list retains its position; horizontal gestures or Shift+wheel switch panels outside text editors.
- Notes keeps its own editor scrolling. Notes and Tasks open separate pages with shared local data.
- Enable **Settings → Layout → Move & resize** to expose a top grip and lower corner handles. Move or resize the current state; Escape cancels a drag. Resizing an open panel vertically switches to fixed height. The tray and closed-island menu also expose this option.

Focus and Break durations can be edited directly in the Focus panel. New values apply to the next session. **Settings → Application → Completion sound** offers Chime, Bell, a local WAV or Off, independent volume and a preview. Completion sound respects the Timer/Focus notification-type toggle. Custom WAV files must be at most 10 MB and 15 seconds.

To suppress automatic YouTube/browser playback previews, turn off **Settings → Controls → Automatic activity → Automatic browser media previews**. Manual island hover and playback controls remain available.

## Background on the v2.5.0 release

The release includes the features below. [Release notes](releases/v2.5.0.md) describe the interaction fixes and verification limits. The [integration report](verification-2.5.0.md) preserves the original test record; the installer remains unsigned.

- Settings keeps its custom caption and resize controls, section index, responsive category navigation, schematic examples and independent island preview. Appearance offers **Settings material**: Solid (the original default), Simulated glass (a WPF gradient), Native Mica or Native Acrylic. Mica is an opaque wallpaper/theme-based foundation; Acrylic is a translucent system blur. Native support requires Windows 11 build 22621 or later. High contrast, disabled Windows transparency, energy saver, remote sessions, unsupported APIs or a failed DWM call produce a Solid fallback with requested/actual status. Windows controls the final native appearance. The scene is schematic; examine the Settings window itself for the material. The layered island contour keeps its existing simulated glass; native island hit testing, shaped transparency, animated resize, physical DPI and performance remain unverified. Layout exports and Appearance reset include the independent Settings material; older `luma.layout.v1` profiles still import.
- Preference reset and local-data migration follow the preservation rules below. Automatic tuck has an adjustable edge, an Always tucked option and a separate manual latch. Manual Hide takes priority over previews and tucking.
- **Application → Updates** checks official stable releases, verifies compatible downloads and offers a separate explicit install/restart action. See [release and signing limits](RELEASING.md); publishing a release does not remove SmartScreen warnings.
- **Application → Notifications** routes OpenScape's own Timer, Focus, Downloads, Updates and failure notices to Notch, Windows, Both or Off. Notices expire without a saved history. This does not read other apps' Windows notifications. **Downloads** is on in the recommended setup and infers arrivals from readable files with stable size in one selected folder; it cannot guarantee that a browser has finished. Originals stay in place; folder paths are excluded from layout exports.
- **Focus → Stopwatch** provides Start, Pause, Resume and Reset, shares its persisted session with hover and detached views, and counts elapsed sleep time. **Layout → Display** offers Primary, Selected or Follow cursor; Follow waits 250 ms on another display and defers during island interaction or manual hide. Detached previews remain where placed. Physical mixed-DPI relocation, hotplug and hardware sleep require device testing.

The targeted native fixture checks API/client setup and captures the composed Settings HWND using Windows.Graphics.Capture. WPF-only scene renders cannot prove a native backdrop, and API success alone does not measure blur strength, GPU-present FPS or physical-DPI behavior.

Hover pages are selected in **Settings → Content** independently of which main panels are visible. Tool-specific pages still require their tool switch. There is no four-slide limit. Clicking a preview opens its target without changing your saved panel order. Check the separate Clipboard history preference, which is on in the recommended setup.

## Shortcuts that stay out of the way

| Shortcut | Action |
| --- | --- |
| `Ctrl+Alt+I` | Open or close the panel. |
| `Ctrl+Alt+H` | Hide or show the entire island. |
| `Ctrl+Alt+T` | Toggle manual tuck. |
| `Ctrl+K` | Search commands while the panel is focused. |
| `Ctrl+Space` | Play/pause when the island header is focused and cover gestures are enabled. |
| `Ctrl+M` | Choose a media session from the focused island header when cover gestures are enabled. |
| `Escape` | Go back or close. |

The panel, visibility and tuck global shortcuts are configurable. Buttons retain their click actions; wheel input on hover previews switches pages. After clicking open a panel, content scrolls normally.

## Compatibility and privacy

<details>
<summary><strong>Media sessions, audio routing, and waveforms</strong></summary>

Controls follow the Windows media sessions exposed by each app. Choose the app in **Media**. Waveforms read matching sessions across active outputs, so a selected Spotify session is not driven by Discord audio.

Choose **Music & sound → Closed media display** for Waveform, Live lyrics, Song title or None. Live lyrics shows one timed line with a short transition and switches to the waveform when lyrics are unavailable, before the first timed line, or during timestamped blank/instrumental sections. Lyrics return at the next vocal line. Instrumental breaks need markers in the LRC data; the app does not infer vocals from the audio. None leaves playback alone and shows idle or the running timer. The media icon separately supports artwork, waveform or None. Countdown, voice and notification feedback keep priority. Waveform animation follows your existing Live animation and Reduce Motion preferences.

Choose Spectrum for frequency bands on the active output, or Amplitude history for session levels. Other sounds on the same output can influence Spectrum. Samples stay in memory and the visualizer does not use the microphone. Optional gentle motion during quiet or unavailable readings is decorative. On main, OpenScape can resolve a browser's hashed media ID through its Windows Apps folder registration. It checks that the audio process uses that exact executable. If there is no match, the meter follows the default output. Muted and zero-volume outputs stay quiet.

Each waveform bar follows a differently delayed level envelope with quick attack and smooth release, giving the original centered waveform more varied motion. Reduce Motion keeps it still.

The visual range adapts to small peak changes in mastered music, so a narrow audio range does not flatten the bars. **Settings → Audio → Live signal** shows whether the selected app has an audible meter, is muted, or is using the optional quiet fallback. No audio or volume is changed by this display.

Mixer rows control individual Windows audio sessions; multiple sessions for one app can appear separately. Output selection changes the Windows default output. Apps with explicit routing preferences may keep their selected device.

</details>

<details>
<summary><strong>Hardware readings, glass, and motion</strong></summary>

- GPU measurements depend on Windows performance counters. Missing readings are labeled unavailable.
- Temperature/fan readings require an already running LibreHardwareMonitor or OpenHardwareMonitor WMI provider. OpenScape installs no sensor driver.
- Brightness feedback requires supported Windows events. There is no brightness slider or DDC/CI support.
- Battery controls hide on PCs without a battery.
- Focus mode manages sessions inside OpenScape; it does not change Windows Do Not Disturb.
- The glass surface uses WPF gradients, reflections, and artwork tint. It does not capture or blur the desktop.
- Animation follows the Windows compositor. Callback cadence does not guarantee GPU-present FPS. Reduce Motion disables continuous animation.

</details>

<details>
<summary><strong>Local data, clipboard privacy, and upgrading</strong></summary>

No account or cloud service is required. [Local lyrics](#local-lyrics-on-main) can be used offline. Online lyric lookups send track metadata to lyric providers. OpenScape does not upload your music files or local lyrics folder. Preferences, timers, notes, tasks, shortcuts, and calendar events stay on this device. Clipboard history is enabled in the recommended setup. Disabling it clears stored clipboard history and images. File shelf entries refer to the originals.

The optional [AI companion](assistant.md) lives in the top island. Hover its character for a greeting and **Chat here / Talk**, or click it to chat inside the island. AI connections start off; simply hovering never starts a microphone or provider request. If enabled, your chosen messages and explicitly enabled audio/screen context go to your configured provider; approved note-reading can send note contents. With optional [cloud speech](assistant.md#direct-cloud-speech-on-main), the selected recognizer receives microphone samples and a selected cloud voice receives reply text. The wake phrase is recognized locally. Provider keys live in Windows Credential Manager, chat history stays in memory, and screen/control permissions last only for the session. **Back to island** keeps a live conversation running; **Stop**, **Esc**, manual hide or Alt+F4 ends it.

**v2.5.0** stores local content and preferences in `%LOCALAPPDATA%\OpenScape`, migrating legacy LumaIsland data as described below. As of v2.22, new installations use an OpenScape folder and setup can choose another dedicated folder. Silent upgrades retain their registered installation location:

```text
%LOCALAPPDATA%\OpenScape\              v2.5 local preferences and content
%LOCALAPPDATA%\LumaIsland\             v2.4.2 data; preserved legacy copy after v2.5 migration
%LOCALAPPDATA%\Programs\OpenScape\     Default per-user installation
%LOCALAPPDATA%\Programs\LumaIsland\    Legacy installation (preserved by silent updates)
luma.layout.v1                         Existing layout-profile format
```

The executable, Start Menu shortcut, app display name, and enabled startup entry use **OpenScape**. Updates recognize previous app names and preserve settings, local content, and startup state. Internal single-instance and uninstall registration identifiers remain compatible.

**v2.5.0:** on first launch, migration copies legacy data into a sibling staging folder, validates JSON and clipboard-image references, then activates the complete copy with a directory rename. External shelf, shortcut and activity targets stay unchanged. If both data folders exist, OpenScape uses its own folder and warns you to review the legacy copy. If migration fails, it uses the legacy folder with a warning; fix the reported permissions or invalid file and restart to retry. Failed staging folders are kept for review and are never loaded as active data.

**v2.5.0 — Application → Reset preferences** offers a category chooser, Reset this category, Reset all preferences and Restore last preference backup. A confirmation describes the affected values. Reset writes a preference backup before changing settings; backup failures abort the reset. Reset and restore preserve startup, clipboard capture/history, shortcuts, Notes, Tasks, shelf, calendar and activity targets. Restore applies preference categories only, so it cannot re-enable clipboard capture or startup from an old backup.

**Show & hide → Automatic tucking** offers Always tucked and an edge height from 0 to 12 DIP (2 DIP in the recommended setup). Fullscreen and maximized rules keep their previous defaults. The configurable `Ctrl+Alt+T` shortcut, tray action and command action toggle a manual tuck latch; the second toggle releases it to automatic rules. Hover reveals a preview without taking focus. Manual Hide stays fully hidden, including when the tuck shortcut is used. Settings reports conflicts between the panel, visibility and tuck shortcuts and failures to register a shortcut already used by another app.

Uninstall through **Windows Settings → Apps → Installed apps → OpenScape**. Full cleanup is selected by default. Uncheck it to keep your data for a reinstall. The current installer is unsigned.

</details>

## Build from source

You need **Windows 11 x64 or ARM64** and **.NET SDK 10**. Publish for `win-x64` or `win-arm64` as appropriate. Do not run an ARM64 executable on an x64 host.

Open [`OpenScape.slnx`](../OpenScape.slnx) in your IDE, or run `dotnet build OpenScape.slnx -c Release` from the repository root. The app project is [`src/OpenScape/OpenScape.csproj`](../src/OpenScape/OpenScape.csproj). The root build script publishes the standalone distribution and runs checks as before.

```powershell
git clone https://github.com/rc9b8hcntp-svg/openscape.git
cd openscape

# Publish the app and installer, then run logic checks.
.\build.ps1

# Also capture interactive desktop diagnostics.
# Quit running instances first and use a fresh output folder for each run.
.\build.ps1 -OutputDirectory '.\artifacts-desktop' -RunDiagnostics
```

Use `-Dotnet 'C:\path\to\dotnet.exe'` to select a specific SDK. Output defaults to `artifacts/`, including the app, installer, licenses, and `unit-report.txt`. The Windows workflow builds and tests pushes and pull requests; interactive desktop diagnostics run separately on a local Windows desktop.

<details>
<summary><strong>Verification and project structure</strong></summary>

Logic checks cover persistence, profile compatibility, audio fixtures, layout, tools, and services. Desktop diagnostics cover rendered bounds, hover navigation, Settings, media sessions, visibility, timers, and idle activity.

Desktop diagnostics use an isolated profile and a muted publisher. They do not change daily playback, routing, microphone state, or clipboard contents. A keep-awake test briefly prevents automatic sleep. Physical hot-plug, other DPI configurations, cross-app drops, hardware volume changes, clipboard-busy behavior, and battery transitions still need device-specific checks.

Performance workloads use a deterministic local media fixture and the same animation and frame-rate settings as the app. Quit other OpenScape instances first:

```powershell
# Demand-driven sampling, editor retention, and window lifecycle checks.
.\artifacts\OpenScape.exe --diagnostics "$PWD\artifacts\performance-checks" --performance-checks-only

# Fourteen scenes, three repetitions, 60 seconds per scene, then 100 window cycles.
.\artifacts\OpenScape.exe --diagnostics "$PWD\artifacts\performance" --performance-benchmark
```

See the [local v2.4.2 performance verification](performance-2.4.2.md) for measured comparisons, app captures, raw runs, and limitations.

The benchmark writes `performance.json`, `retention.json`, progress, and screenshots. CPU is normalized across all logical processors. WPF callback intervals describe callback pacing, not frames presented by the GPU; GPU utilization is left unavailable when it cannot be measured reliably. Synthetic media isolates UI work and does not replace device-specific Spotify, audio-routing, or hardware checks.

| Files | Responsibility |
| --- | --- |
| `OverlayWindow`, `CompactOverlay`, `PeekCarousel` | Overlay states, panels, and hover navigation. |
| `SettingsWindow`, `SettingsCustomization`, `CustomizationProfile` | Settings, previews, and layout profiles. |
| `Services`, `MediaAudioMeter`, `AudioDevices`, `AudioMixer`, `MixerOverlay` | Windows media and audio controls. |
| `SystemMonitor`, `HardwareMonitor`, `SystemMonitorOverlay` | System sampling and presentation. |
| `Productivity`, `UtilityServices`, `UtilityOverlay`, `RoadmapOverlay` | Local content and tools. |
| `Motion`, `LiveActivity`, `IslandGeometry`, `FramePerformance` | Motion, shape, activity, and pacing. |
| `App`, `Models`, `Native`, `Installer` | Lifecycle, storage, Windows integration, and installation. |
| `*Tests`, `Diagnostics`, `MediaFixture` | Logic and desktop verification. |

</details>

## Source layout

The repository root contains the solution, build entry point and project documentation. Application code lives under `src/OpenScape/`:

| Directory | Responsibility |
| --- | --- |
| `Application/` | App lifecycle, storage/models, native integration, profiles and installer. |
| `Features/Media/` | Media sessions, waveform input, audio devices, mixer and feedback. |
| `Features/System/` | System/hardware sampling and monitor views. |
| `Features/Productivity/` | Notes, tasks, clipboard, calendar and utility views/services. |
| `Features/Activities/` | Live activity visuals and shared stopwatch state. |
| `Features/Interaction/` | Drop shelf, detached previews and shared gesture behavior. |
| `Features/Launch/` | App catalog, icons, target picker and launcher presentation. |
| `UI/Island/` | Closed/hover/expanded surfaces, carousel, panel navigation and feedback. |
| `UI/Settings/` | Settings window, categories, controls and contextual previews. |
| `UI/Shared/` | Common controls, icons, color picker, scrolling and thumbnails. |
| `Motion/` | Animation, frame pacing and island geometry. |
| `Tests/` | Logic checks run by the existing `--self-test` command. |
| `Diagnostics/` | Isolated desktop, performance and showcase checks/fixtures. |
| `Assets/` | Runtime app icon. `Theme.xaml` remains at project level for its stable WPF URI. |

`Assets/` at the repository root holds documentation imagery; runtime assets belong to the app project. Third-party notices live in `licenses/` and are embedded under their existing resource names. The published filenames, namespaces, storage paths and installer behavior are unchanged. CI uses the root `build.ps1`, which resolves the app project from its own location.

## Contribute

Found a bug or have a feature idea? [Open an issue](https://github.com/rc9b8hcntp-svg/openscape/issues) with your Windows version, app version, and steps to reproduce it. Screenshots are helpful; remove personal content before sharing them.

See [the roadmap](roadmap.md) for implemented capabilities and proposed additions. NotchNook and Vorssaint are feature references; their assets and implementations are not bundled.

## License

OpenScape is available under the [MIT License](../LICENSE). Copyright (c) 2026 BillyNabil.

Dependency notices: [NAudio](../licenses/NAudio-LICENSE.txt), [Lucide](../licenses/LUCIDE-LICENSE.txt), [.NET](../licenses/DOTNET-LICENSE.txt), and [.NET third-party components](../licenses/DOTNET-ThirdPartyNotices.txt).


### Find your way around Settings

Settings opens at **Start here** with shortcuts for appearance, dock position, widgets, Naby AI and app preferences. Category titles stay above the scrolling form. Controls are directly visible within each category. Technical details remain optional. Search opens the matching page and control.

The live dock preview appears in visual categories such as colors, ambience, position, motion and music. Naby AI uses its own full-width setup surface instead of a dock preview. In **Naby AI → Chat**, choose the active connection, read its status, then use **Edit connection** only when details need changing. **Add or manage connections**, **Images & files**, and advanced protocol/voice fields are separate expandable groups. Changes still use the existing Save provider and draft protection. Use **Get started** for chat, voice or Hermes setup; **More** holds optional companion preferences.


### Voice settings at a glance

Voice setup displays four sources directly: Online provider, On this PC, External server, and My model files. The selected source is marked. Wake word, Models, and Check audio each have a dedicated tab with its controls already visible. Local setup keeps language, model selection and installation in the main flow; detailed hardware profiles and model specifications remain optional. Selecting a source previews its setup; use its Save or Install & use button to apply it.


### Choose features and background work

Open **Widgets & tools → Feature usage**. Use essentials selects music, clock, timer and focus, and keeps the other widgets off. Customize opens the individual switches. Notes, tasks, files and running sessions are preserved. Clipboard capture and AI/wake listening remain separately controlled; this preset does not silently stop or enable them.

Connect to music apps disconnects Windows media session listeners and clears held track artwork when off. It reconnects on enable without stopping playback. Media discovery also stops when neither the media widget nor its hover page is enabled. Downloads has its own watcher switch. The brightness event watcher stops when brightness feedback is off. Shared audio meter resources are released after idle demand, and spectrum capture already expires without a visible consumer. Weather requests are shared between views; an update that has started finishes in the background (15-second limit) so the next glance is current. Weather refreshes on its own only while its widget, tool or hover page is enabled with a city: every 30 minutes while you use the PC, after 20 minutes while it is on screen, shortly after resume or reconnecting, and with 1–30 minute backoff after failures. The status shows the update time, or the outlook's age once it is older than 45 minutes. Visible animation settings and frame limits are unchanged.

Lyrics matching depends on the song metadata and timed lyrics catalog. Live/remix editions, missing artist fields and missing playback timelines may prevent syncing. The app does not extract the private lyrics displayed inside Apple Music or YouTube Music. Use a local timed LRC file for a matching track if needed. Selecting Live lyrics or enabling panel lyrics permits track title, artist and duration to be sent to the configured lyric sources while a lyrics view is visible.


Closed-dock lyrics center short lines. Longer lines appear as width-measured phrases with crossfades, without changing dock dimensions; the next lyric timestamp always takes priority. Hovering keeps the standard music preview with artwork and playback controls. Reduce Motion keeps the text still. Lyrics lookup remains shared with the media panel and stops when no lyrics view needs it.


Long closed-dock lyric lines now use width-measured phrases, replacing horizontal marquee clipping. Words stay intact when they fit; unspaced scripts or exceptionally long words split at text-element boundaries. Phrases share the LRC line's duration proportionally to text length, with crossfades between phrases. These are display timings derived from line timestamps, not word-level karaoke timestamps. The standard media hover is unchanged.


### A comfortable first setup

New installations offer Music, Productivity, AI or Custom as a starting point. Music selects media, volume, clock and weather. Productivity selects timer, focus, clock, notes, tasks and calendar. AI selects voice, clock and notes, then continues to connection setup. Custom keeps your selections editable. The next step chooses dock position and widgets. Skip setup keeps existing preferences. Presets only choose widgets; they do not enable microphone listening or clipboard capture, download models, or change provider credentials. Existing users can reopen the guide from Start here.

**Start here → Your setup** shows music, chat, voice, lyrics and weather status with a next-action button. Saved connections are distinguished from connections checked successfully; installed local models are not advertised as verified speech. These statuses use local state and do not initiate API requests or microphone checks.

After a saved appearance, dock layout or widget change, **Undo** appears beside the Settings save feedback. It restores the last saved batch of those preferences. Slider movements within one autosave batch count as one change. Undo preserves saved content, provider credentials, microphone permissions, clipboard history and background-service switches. It is available for the current Settings window; it is not a full application rollback.


### Microphone input (2.22)

Open **Settings → Naby AI → Voice**. Choose your microphone at the top; the selection saves immediately and is used by realtime voice, local speech, wake detection and audio checks. **Windows default microphone** follows the Windows default input. **Refresh inputs** detects newly connected devices. If a saved device is unavailable, choose another input; Naby does not silently switch to a different microphone.

Choose **Test microphone** to see input levels during a four-second check. This check stays on your PC and does not contact a provider. **Cancel test** stops it early. Wake listening temporarily releases the microphone during a test and resumes afterward if it was armed. Transcription checks are separate and use your configured speech service.

### Installation folder (2.22)

Setup includes **Browse…** and a folder field. Select a parent directory and setup adds a dedicated **OpenScape** folder, or type a full path ending in OpenScape. Your account must have write access. Preferences remain in `%LOCALAPPDATA%\OpenScape`, separately from the installed files. Close the running app from its tray menu before updating or moving it.

For unattended installation: `OpenScape-win-x64-Setup.exe --silent --install-dir "D:\Apps\OpenScape"`. Without `--install-dir`, silent upgrades use the registered folder, including legacy LumaIsland installations. Run interactive setup to move a legacy installation. Uninstall offers complete cleanup by default, including downloaded speech models, local preferences and history, caches and saved API keys. Clear the cleanup checkbox to keep your data. Unrelated files in the chosen install folder and imported models outside OpenScape stay untouched. After restoring a pre-2.22 app into a custom folder, use the latest official setup manually to update it again; that old app cannot discover custom installations.


### Complete uninstall and fresh installation (2.23)

Open **Settings → General → Uninstall OpenScape…**, **Uninstall OpenScape** in Start, or the OpenScape entry in Windows Installed apps. The dialog selects **Also remove my data and downloaded ASR / TTS models** by default. This removes managed speech models and engines, current and preserved legacy profiles, downloaded updates/rollback files, app-specific temporary/runtime caches, history and OpenScape API keys in Windows Credential Manager. Uncheck it to preserve data for a reinstall. For unattended removal, `Uninstall.ps1 -Quiet` performs full cleanup; `-Quiet -KeepData` preserves user data.

Imported model files outside OpenScape and Microsoft/Windows shared runtimes or installed system voices are not app-owned and are kept. Cleanup rejects links and junctions instead of following them into other folders. If it reports a locked file or a linked folder, resolve that issue and retry; it does not report success after a failed deletion.

A reinstall could previously reuse old preferences because uninstall retained the profile. Full cleanup prevents the old LumaIsland profile from being migrated back on the next install. The complete v2.23 factory snapshot covers all persisted preference fields except personal shortcuts; it resets device IDs, location, private paths and transient notification snoozing. New profiles get the same selected daily layout and behavior, including clipboard history, download alerts, lyrics, startup, notification routing/quiet hours and the available Naby companion. The installer exposes startup explicitly; no microphone or account connection is copied. Automatic update checks are on; automatic downloads are off in this snapshot. Existing saved profiles keep their explicit choices on upgrade.

## Lyrics search and power plans

In the **Lyrics** menu, choose **Lyric text → Original** or **Japanese Romaji**. The same preference is available in **Settings → Music & sound → Lyrics → Lyric text**. Original is the default. Romaji converts Japanese kana and dictionary-supported kanji to Latin-letter readings offline, preserves English text and punctuation, and keeps every original line timestamp and instrumental marker. It applies to both the music panel and closed dock. This is a reading aid, not a translation; names, uncommon words and creative sung readings can differ from the generated reading.

The bundled Japanese dictionary is loaded only in a short-lived converter process after Romaji is selected for Japanese lyrics. It exits after conversion, retains no dictionary process in the background and sends no lyrics to a service. A small memory-only cache allows switching back to an already converted song without converting it again. The original remains available while conversion runs and if conversion fails. Switching to Original cancels pending conversion.

### Local lyrics on main

In **Settings → Music & sound → Lyrics**, choose **Choose lyrics folder…** and select a local music folder. Choose **Automatic** in the player. This option is off by default and is available in builds after 2.27.0. Selecting a folder does not enable lyrics display by itself.

- For a track called `Sample`, try `Sample.lrc` or `Artist - Sample.lrc`. Numbered filenames such as `01 - Sample.flac` and `01 - Sample.lrc` work too. The title comes from the active Windows media session. Matching ignores accents and favors a matching artist. If two filenames are equally good matches, choose a file manually with **Local LRC…**.
- Naby reads the matching timed `.lrc` first. Next it tries embedded MP3 ID3v2.3/2.4 lyrics (millisecond SYLT, USLT and common TXXX labels), FLAC, Ogg Vorbis and Opus lyric comments, and the `©lyr` field in MP4/M4A containers. AAC files need an MP4 container or an ID3 tag. Timed text drives live lyrics. Plain lyrics appear in the expanded player, and the closed dock falls back to the waveform.
- A match in any language skips online lookup. With **Use local lyrics only** on, online sources are unavailable even if no file matches or you forget the folder. Leave it off to use the usual online search after a local miss. Choosing a specific online provider manually bypasses local lookup when online search is allowed.
- The scan runs when lyrics are needed, to eight subfolder levels, with limits of 1,024 folders and 25,000 entries. For larger collections, select a narrower folder. Hidden, offline and linked entries are skipped. Use UTF-8 or a Unicode byte-order mark for sidecars up to 512 KiB. For compressed ID3 frames, tags with the ID3 unsynchronisation flag, or other unsupported layouts, use a timed sidecar. After editing files, use **Retry lyrics**.
- The folder setting remains in this PC's preferences and local preference backups. Layout exports exclude it. **Forget lyrics folder** clears the selection and leaves the files alone.

### Online sources

**Automatic** is the default lyrics source. It works from the current player’s title, artist and duration, so a YouTube Music or Apple Music session can use the same public catalogues as Spotify. It removes presentation labels such as “Official Video” and “- Topic” from search queries, preserves version labels such as Live/Remix, and can extract an artist from an explicit “Artist - Song” title. It does not read browser history, cookies or account tokens.

By default Automatic checks online lyric content and accepts detected English, Japanese or Korean. Other detected languages, including Spanish translations, are skipped even when song metadata matches. Detection is offline and runs away from the UI thread; very short or ambiguous lyrics can still be difficult to identify. A rejected result does not stop the other source from completing. Manual provider choices and local imports remain explicit choices.

Automatic searches LRCLIB and BiniLyrics with at most two sources in flight. If neither returns a matching timed result, it tries BetterLyrics and LyricsPlus. The first matching result is used and the remaining requests are cancelled. Each source attempt has a 3.5-second budget within an 8-second overall budget. Catalogue results are checked against the normalized title, artist and available duration; direct metadata lookup services provide their own track matching. Results are kept in a bounded, memory-only cache across dock collapse/reopen. Missing metadata, catalogue coverage or a different video edit can still prevent a reliable match. Choose a manual source or Local LRC in those cases.

In the music lyrics panel, open the compact **Lyrics** source menu. Retry and Local LRC are in the same popover. **Custom API…** opens the optional advanced search dialog. Tap **LRCLIB** or **BiniLyrics** in the provider list to fetch synced versions, or choose **Custom LRCLIB-compatible API** and enter its HTTPS base URL (HTTP is allowed for a local server). A provider tap fetches from that source. Metadata is sent only to the selected provider and its required document/catalogue endpoints (such as lrc.red documents or Apple catalogue lookup for PaxSenix). BiniLyrics results can load TTML from lrc.red or its own API; original line timestamps are preserved. Select a result to use it for the current track; a track change prevents applying an old result. Custom servers must implement the LRCLIB `/api/search` JSON format. The menu includes lrc.red, BiniLyrics, BetterLyrics, BetterLyrics Potato (Portato), PaxSenix, PaxSenix: Spotify, PaxSenix: Musixmatch, LyricsPlus, Unison, YouTube captions, YouTube Music, KuGou, LRCLIB and Musixmatch. The two authenticated PaxSenix variants require your API key; direct Musixmatch requires a developer API key with the appropriate account access. Keys are entered in the app and kept in Windows Credential Manager. YouTube sources require a watch link or video ID for the current track, because Windows session metadata does not expose it. Their public web endpoints can be unavailable for some videos, sessions or regions; signed-in YouTube/OAuth access is not implemented. Plain lyrics from YouTube Music or Musixmatch are displayed without invented synchronization; the closed dock retains waveform fallback. Provider availability, authentication and catalogue coverage are separate from having an adapter. Source selection is remembered for the current app session and subsequent visible tracks; video links remain tied to their original track. Local LRC import remains available. Selected lyrics remain session-only.

Enable **Power plan** in **Settings → Widgets & tools**. The widget lists the plans Windows exposes, marks the active plan and changes it only after **Apply power plan**. Refresh re-reads Windows state. Some PCs expose just one plan; manufacturer/Windows power modes are separate from legacy power plans. Errors are shown in the widget. There is no background polling while the widget is closed.

The preview volume slider no longer re-enumerates output and microphone devices on every value change. Volume writes reuse the endpoint maintained by the device-change monitor, and identical notifications no longer trigger redundant global UI updates. Real drag smoothness still depends on audio drivers and should be checked on the installed build.

## Theme, colors, languages and voice (2.27)

**Look & colors → Theme** chooses **Dark** (the default), **Light** or **Follow Windows**, which switches with the Windows app mode. Light gives the dock and Settings light surfaces with dark text; colors you picked yourself stay as chosen. In **Color & material**, turn off **Use same color for both states** to give the closed and tucked dock its own **Collapsed island color** and **Collapsed island opacity**; hover and the open panel use the **Expanded island color**.

**General → Language & accessibility** now includes Русский, Українська and 한국어 alongside English, Español and Bahasa Indonesia. Anything not yet translated shows in English. See [translating.md](translating.md) to improve a translation.

Live voice pauses the microphone while Naby speaks, so open speakers can't make it interrupt itself. With headphones, turn on **Let me interrupt Naby while it speaks (use headphones)** in the AI microphone settings to talk over it.

**Music & sound → Audio behavior** has **Switch to the app that starts playing** (Auto source follows playback; a hand-picked source stays pinned) and **Exclude browser media sessions**. Players that share no position with Windows, such as Telegram Desktop, show a note instead of a progress bar; the hover preview's progress bar can be clicked or dragged to seek.

OpenScape is free. **General → About OpenScape**, the card at the end of **Start here** and **Support OpenScape** in the tray menu link to Saweria and Ko-fi if you'd like to support development. See [security.md](security.md) for antivirus reports and the network connections each feature makes.
