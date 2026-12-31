# FiveStrap

Roblox Bootstrapper | FiveStrap

A Roblox launcher for Windows and macOS with FPS controls, graphics presets, custom FastFlags and a Spotify overlay. Independent project, unaffiliated with Roblox or Spotify.

## Windows

Build with Windows PowerShell on 64-bit Windows 10 or 11 with .NET Framework 4.8. From the repository root run the following commands.

```powershell
Set-Location windows
.\build.ps1
```

The build writes one reusable `FiveStrap.exe` in the windows directory. Close the running launcher before replacing it. Choose an installed Player, quit Roblox, then select **Apply** or **Launch Roblox**. Open **Graphics → Custom FastFlags** to paste a JSON object. The lowest preset sets level 1 once and keeps the in-game slider adjustable. Some individual effects stay overridden until cleared.

Right-click an overlay to hide it. With Roblox focused, press Ctrl + Shift + F7 for Spotify, F8 for the FPS counter or F9 for both. The Windows counter measures Direct3D frame submissions and may need administrator approval. When the FPS reader starts it cleans up abandoned FiveStrap traces. If the reading stays blank, select D3D11, relaunch Roblox and toggle the counter. Spotify controls use Windows media sessions.

## macOS beta

The native app targets macOS 12 or newer on Apple silicon and Intel. Install Roblox Player from [Roblox](https://www.roblox.com/download), open it once and quit with Command + Q. To build locally, install Xcode Command Line Tools and run the following from the repository root.

```sh
bash macOS/build.sh
```

Open `build/FiveStrap.app`. The local build is ad-hoc signed. It has no Apple Developer ID or notarization. macOS may block downloaded builds. The **Mac build** workflow also builds a universal app and checks both architectures.

Use **Settings** to select Roblox.app, check LIVE, or enable the Spotify mini player. Command + V pastes JSON into Custom FastFlags. **Apply** saves changes after backing up preferences. **Restore last backup** replaces the most recently saved files, including later edits. Roblox can limit custom frame rates or ignore flags. The Mac launcher saves the requested FPS target, including when the original preferences omit FramerateCap. Test with 120 FPS first. Roblox may ignore unsupported targets or run below the limit.

By default, flags go to user preferences. If Player ignores them, open **Graphics**, enable **Also load FastFlags from Roblox.app at launch**, and use **Launch Roblox**. This optional mode adds a temporary ClientSettings file to the verified Player bundle, which can cause macOS signature checks to fail. It never replaces an existing file. FiveStrap checks the temporary file before removing it after 30 seconds, on quit, or at the next startup. If Player fails to open, turn this option off. Use the official installer to repair a damaged installation. Browser Play uses saved settings when routed through FiveStrap.

The Mac beta uses the built-in Roblox statistics display (Fn + Shift + F5). The Windows FPS counter, Windows shortcuts and renderer overrides are unavailable on Mac. Spotify desktop automation needs permission on first use. The minus button hides the mini player. Restore it with **Settings → Show player**. Repeat uses Spotify’s repeat setting. Overlay visibility in full screen can vary.

## Privacy and storage

- Windows stores preferences and backups under `%LOCALAPPDATA%\FiveStrap`. Mac uses `~/Library/Application Support/FiveStrap`, edits `~/Library/Roblox/GlobalBasicSettings_13.xml` and manages `~/Library/Preferences/com.roblox.Roblox/ClientAppSettings.json`.
- LIVE checks contact Roblox. Optional synced lyrics send track title, artist, album and duration to [LRCLIB](https://lrclib.net/docs) after opt-in. The moving waveform is decorative. No audio is recorded.
- See [Roblox’s FastFlag allowlist](https://devforum.roblox.com/t/3966569). FiveStrap skips the overall quality lock. Only supported flags can take effect.

See [the changelog](CHANGELOG.md) for update descriptions.



### Mac launch checks

Quit Roblox with Command + Q before starting a fresh session. Use **Performance → Test 30 FPS** and **Launch Roblox** to check a target below a 60 Hz display limit. This selects 30 until you change it back. The Performance panel compares the saved target and selected flags with the files on disk. Browser Play rebuilds both from the saved profile before a cold start.

For selected FastFlags, choose **Use Player folder** when prompted if user preferences alone have no effect. The temporary file can cause app signature checks to fail. If you choose **Preferences only**, the setting remains available under Graphics. **Clear overrides** removes the managed flags.

During startup FiveStrap checks the beginning of new local Player logs for selected flag names in LoadClientSettingsFromLocal entries. It shows counts only and never uploads log contents. Missing log entries are inconclusive. A matching file or log entry does not guarantee a visible effect.

### Mac FPS overlay

On macOS 12.3 or later, enable **Settings → Draggable FPS counter**. Grant Screen Recording access and reopen FiveStrap if prompted. The overlay follows the foreground Roblox window. Drag to move it, right-click to hide it, and use Settings to show or reset it.

FiveStrap counts complete ScreenCaptureKit frames for the Player window using timestamps. It does not save or send frames. **CAP** is the saved target. Window updates can be limited by the display, capture rate or an idle scene. Compare 30 and 60 FPS in a moving scene, and use Roblox’s own stats for render rates above your display refresh rate.

## FPS targets

Enter a whole number from 1 to 5,000 or drag the slider. Common frame rates have more space for fine adjustment. Roblox may clamp or ignore the requested limit.

## Discord Rich Presence

Turn on **Discord Rich Presence** in Settings with Discord desktop open. Leave FiveStrap running or minimised. Enable activity sharing in Discord if friends cannot see your game. Only other viewers see the buttons. **Open Roblox game** opens the public game page. **Download** opens the latest FiveStrap GitHub release. A small GitHub badge on the game icon links to the source repository on supported clients.

This is off by default. While enabled, FiveStrap reads local Roblox Player join events, looks up public game information on Roblox and sends Discord the experience name, icon, public game page and FiveStrap GitHub link. The card never includes launch tickets or private server links. While Spotify desktop plays, the second line shows just the track and artist. For tracks with a known duration, FiveStrap switches to Discord’s Listening activity and sends both timestamps for the native progress bar. Discord controls the layout. The Roblox game stays in the details even with the overlay hidden. FiveStrap checks for changes about every two seconds and allows at least four seconds between song updates. Pausing switches back to Playing and removes the song and progress bar until playback resumes. Mac may request Automation access for Spotify.

Leaving the game, quitting FiveStrap or switching off the setting disconnects the presence. Game detection depends on Player log availability and format.

## Automatic Roblox installation

**Update Roblox on Play** is enabled by default. Clicking Play on the Roblox website checks LIVE, installs an available update before opening the requested game and skips installation during active sessions. FiveStrap must handle browser links. Allow time for downloads and any operating system prompts. A game link can expire during a long update. Press Play again if that happens.

Windows uses the signed Roblox installer with Automatic and LIVE. Explicitly selected builds are left alone. Mac downloads the official Player ZIP and verifies its version, developer team and signature before switching to a copy inside FiveStrap’s Application Support folder. Turn off **Update Roblox on Play** to keep a specific Mac build. This setting is independent of launcher updates.

## Play from your browser

A compact FiveStrap window shows launch progress while the Player starts. It centers on the display under the pointer and scales with the available logical resolution.

In Settings, turn on **Open browser games with FiveStrap**. Keep the launcher in its current folder. Click Play on roblox.com and accept the browser prompt. FiveStrap forwards the game link directly to the selected Roblox Player. Save your preferences with Apply before using the browser. Windows uses the selected installed build or checks LIVE, and avoids writing settings while Player is running.

The switch controls both roblox-player and roblox links for your account. On macOS, approve each system prompt and choose an official Roblox.app. Turn the switch off before moving or removing FiveStrap to restore the previous handlers. If another launcher takes over, enable it again. Roblox Studio links are unchanged.

## Launcher updates

At startup FiveStrap checks the Roblox LIVE version in the background. The Player row shows the comparison. Get Roblox in Settings remains available for manual installation. **Check now** checks both products.

Starting with v1.6.1, FiveStrap checks GitHub Releases at startup and every four hours while open. It downloads a newer signed stable release for your platform and installs it when you quit. Keep the app in a writable folder. Open Settings to turn automatic updates off or choose **Check now** to download and install on quit. The Roblox LIVE channel is separate.

Older versions need one manual upgrade. Download the [latest release](https://github.com/nzrolla/FiveStrap/releases/latest) and replace the old EXE or app. The updater verifies an RSA signature and a SHA-256 digest. These signatures are separate from Windows Authenticode and Apple notarization.

### Publishing updates

1. Increase the three-part version in the Windows assembly, Mac plist and both interfaces. Increment the Mac bundle build number. Build and test both platforms from the release commit.
2. Place FiveStrap-1.6.exe and FiveStrap-macOS.zip in one folder. On the release computer run `./tools/Sign-Update.ps1 -Tag v1.6.2 -Directory PATH` with the actual tag and folder. This uses the private key in the publisher's Windows user key store. Keep that profile and key safe. Losing access requires a manual upgrade to trust a new key.
3. Create a draft GitHub release with that tag, attach both unchanged files, and append both generated HTML comments to the release notes. Verify the uploaded SHA-256 digests before publishing as latest stable. Keep the signature comments when editing the notes.
