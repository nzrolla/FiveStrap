# Updates

## 2027-01-01 · FiveStrap v1.6.13

- Fixed a Windows startup crash with Discord Rich Presence enabled by waiting for the window dispatcher before polling.
- Windows now cleans up abandoned FiveStrap frame tracing sessions when the FPS reader starts. This fixes a dash or zero reading when stale sessions block Direct3D events.
- Added a launcher message if the counter cannot find frames. The Mac counter is unchanged.

## 2027-01-01 · FiveStrap v1.6.12

- Show a native Discord Listening progress bar for timed Spotify tracks while retaining Roblox game details. The song line now shows only the title and artist.
- Added a Download button for the latest GitHub release and a GitHub badge linking to the repository. The game button still opens the Roblox page.

## 2027-01-01 · FiveStrap v1.6.11

- Discord now counts elapsed Spotify time continuously on Windows and Mac. Track duration stays next to the artist.
- Resynchronise after a seek or track change. Clear the music timer while paused and keep the Roblox game visible.

## 2027-01-01 · FiveStrap v1.6.10

- Added optional Discord Rich Presence to Windows and Mac Settings with the Roblox game name, icon, public game page and FiveStrap GitHub buttons.
- Show the active Spotify track, artist and playback progress independently of the overlay.

## 2026-12-20 · FiveStrap v1.6.9

- Windows now edits only the requested Player preferences. This preserves Roblox's encoded tutorial data and prevents repeated FPS changes from inflating the settings file.
- Incomplete or oversized XML no longer stops the Windows launcher from opening. The Mac build keeps feature parity with v1.6.8.

## 2026-12-17 · FiveStrap v1.6.8

- Check for Roblox updates on browser Play and install newer LIVE versions before forwarding the game link. Skip installs during active sessions.
- Added a separate Update Roblox on Play setting. Windows keeps explicit build selections. Mac installs a verified copy inside FiveStrap’s support folder.

## 2026-12-17 · FiveStrap v1.6.7

- Fixed an invalid Mac signature requirement that rejected the official Player during browser launches and temporary FastFlag delivery.
- Verify the signed Roblox team and Player identifier through macOS Security. Report cleanup and signature failures separately. Skip temporary delivery when no flags are selected.
- Added a Mac build test against the official LIVE package. The test does not start or redistribute Roblox. Windows receives the matching updater version.

## 2026-12-17 · FiveStrap v1.6.6

- Rebuild the Mac FPS target and selected FastFlags from the saved profile on browser cold starts. Merge fresh Player preferences on direct launches and preserve other values.
- Write managed flag values in text format and offer Player folder delivery on first use. Exclude installer-only apps from Player selection.
- Show saved versus on-disk targets, local flag counts and startup log evidence in Performance. Add a 30 FPS test preset. Windows receives the matching release version.

## 2026-12-17 · FiveStrap v1.6.5

- Center the browser loading panel on the display under the pointer and adjust its size for 1440p, 4K and scaled displays.
- Raise the Windows and Mac FPS target to 5,000. Keep fine slider control at lower rates and allow exact typed values.

## 2026-12-17 · FiveStrap v1.6.4

- Added a draggable Mac window FPS counter with saved position, reset, right-click hide and a separate saved cap label.
- Added an animated browser launch window on Windows and Mac.
- Check Roblox LIVE at startup alongside the existing launcher updater. Keep the selected Player build and support manual checks.

## 2026-12-17 · FiveStrap v1.6.3

- Fixed Mac saves when the FPS preference is missing, zero or negative. Remember the target for browser launches and verify preference writes.
- Added an optional temporary ClientSettings file for Mac Player builds that ignore FastFlags in preferences. Added Mac file recovery and WebKit tests. Windows only receives a version bump for the updater.

## 2026-12-17 · FiveStrap v1.6.2

- Open Roblox Play links with FiveStrap on Windows and macOS. Settings can restore previous handlers.
- Refreshed buttons, preset selectors, navigation and the FPS slider. Added hover lifts, press feedback and directional tab transitions.

## 2026-12-17 · FiveStrap v1.6.1

- Added automatic launcher updates for Windows and macOS with Settings controls, release signature checks and installation on quit. Older releases need a one-time manual upgrade.

## 2026-12-17 · Mac build verification

- Corrected the architecture verification command so the workflow can package the signed application.

- Resolved a macOS SDK naming collision, updated the app picker, and added a startup check that loads the launcher and music views using sample data.

## 2026-12-17 · Mac beta and Windows 1.6 source

- Added an Apple silicon and Intel launcher with the FiveStrap theme, installed Player selection, LIVE lookup, frame cap, one-time low graphics, custom JSON flags and preference recovery.
- Added a Mac Spotify mini player with playback, progress and optional timed lyrics.
- Added a macOS build script and automated checks. Live Mac gameplay still needs testing.
- Imported the existing Windows 1.6 launcher, including separate Spotify and FPS visibility controls. This update leaves the Windows executable unchanged.
