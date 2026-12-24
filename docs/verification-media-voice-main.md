# Verifying media, lyrics and voice on main

The Windows 2.27.0 installers predate these changes. Use a build of the branch under test. The [Windows workflow](../.github/workflows/windows.yml) builds the x64 app and checks logic, preference migration, installer cleanup, the optional News widget and the speech settings editor.

## Run focused Windows checks

Run these commands from the repository root in PowerShell with the .NET 10 SDK. Run the media session scenario when you can temporarily switch the active Windows media session. It creates a silent local player, sends transport commands to the test player and disposes it on completion. The other media scenarios exercise WPF views and may read the current output meter. The notification scenario can check access to Windows notification sources. Inspect diagnostic files before sharing them.

```powershell
./build.ps1 -OutputDirectory artifacts
$exe = (Resolve-Path './artifacts/OpenScape.exe').Path
foreach ($name in @('media-session', 'media-footer', 'closed-waveform', 'media-ux', 'notification-center', 'speech-setup', 'voice-layout', 'assistant-presentation', 'news')) {
    $report = Join-Path $PWD "outputs/check-$name"
    $arguments = @('--diagnostics', ('"' + $report + '"'), '--isolated-diagnostics', "--$name-only")
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Check $name failed. See $report/integration-report.txt" }
}
```

| Scenario | What to look for |
| --- | --- |
| `media-session` | Artwork changes while the song title stays the same. Repeated metadata and play/pause events preserve the same bitmap. Seeking moves the test player's actual position. |
| `media-footer`, `closed-waveform` | The missing-position message has its own row, device controls fit, and paused playback settles to a quiet waveform. |
| `media-ux` | Karaoke holds between timed words. The local-only switch takes effect immediately and can be switched back. |
| `notification-center` | The panel stays open when it shrinks. Alerts added while it is open remain accessible after closing it. |
| `speech-setup` | Test keys remain in memory. Changing a cloud recipient clears confirmation. Removing one key leaves the other provider alone. |
| `voice-layout`, `assistant-presentation` | Controls remain usable at narrow widths and with larger text. Test conversations use synthetic input. |
| `news` | Connecting, disconnecting, refreshing and handling bad responses use generated stories and a simulated service. |

## Reproduce a browser cover change

Use a test page with an audio element and the [Media Session API](https://developer.mozilla.org/en-US/docs/Web/API/MediaSession/metadata). Keep OpenScape on the same media source throughout. Start with a track and a red cover. Change the title while retaining the old cover, then publish a blue cover 800 ms later. Update the title and publish a green cover. Change just the cover to orange. All four colors should appear without reselecting the player.

With Zen 1.27b on Windows 11 and a Realtek output, a temporary profile playing a generated 45-second track exposed both delayed and artwork-only changes. OpenScape decoded all four covers. A 50% seek reached 22.50 seconds. The meter initially used the default output. After resolving the browser's registered Windows app ID it read the matching app session. A player that omits duration or disallows seeking still cannot be scrubbed.

## Local lyrics

Use a temporary music folder with a file named `Artist - Sample.flac` and a timed `Artist - Sample.lrc`. Pick the folder under **Music & sound → Lyrics**. In **Automatic**, confirm the sidecar wins. Move the sidecar out of the test folder and use **Retry lyrics** to check embedded tags. Repeat with a missing title and **Use local lyrics only** on.

The [tests](../src/OpenScape/Tests/LocalLyricsTests.cs) count outgoing HTTP calls using an in-memory handler. They cover malformed tags, duplicate matches, folder changes, cancellation, and online fallback. Additional format checks used short generated MP3, FLAC, Ogg Vorbis, Opus and M4A files with an LRC timestamp at 300 ms. Each returned the expected text and time.

## Voice and privacy

The automated voice tests do not call paid speech services. They check the outgoing HTTP requests, silence filtering, key isolation, provider switches, and one-reply completion over simulated OpenAI Realtime and Gemini Live connections. Use the [voice setup guide](assistant.md#direct-cloud-speech-on-main) for an optional end-to-end test with an account you control. Check audio can incur provider charges. Keep keys, audio, chat history and personal folder paths out of public reports.

## WinGet

[The 2.27.0 submission](https://github.com/microsoft/winget-pkgs/pull/457913) tracks the already published Windows installers. Verify the three submitted manifests together using [winget validate](https://learn.microsoft.com/en-us/windows/package-manager/winget/validate). Compare each installer SHA-256 with both the published file and its entry in `SHA256SUMS`. A local build from a newer commit has different hashes.

For future packaging, [the package checks](../tools/Test-ReleasePackage.ps1) compare executable architecture, portable archives, checksums, notices, silent installer flags and the [privacy link](guide.md#compatibility-and-privacy). Successful local validation does not establish that Microsoft has approved or indexed a submission.
