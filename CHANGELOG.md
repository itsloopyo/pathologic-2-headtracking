# Changelog

## [Unreleased]

### Added

- A setting set to `default` in `CameraUnlock.ini` takes its value from `Defaults.ini`, which every head tracking mod that keeps its settings in `CameraUnlock.ini` reads. Head tracking mods that keep their settings in another file do not read it, and neither do earlier versions of this mod. Writing a value in place of `default` changes that setting for this game only. When the mod saves a setting that a hotkey changed in game, it writes the new value in place of `default`, so that setting no longer follows `Defaults.ini` in this game until you set it to `default` again.
- `Defaults.ini` is `%AppData%\CameraUnlock\Defaults.ini` on Windows; `$XDG_CONFIG_HOME/CameraUnlock/Defaults.ini` on Linux, or `~/.config/CameraUnlock/Defaults.ini` where `XDG_CONFIG_HOME` is not set, under Wine and Proton too; and `~/Library/Application Support/CameraUnlock/Defaults.ini` on macOS. The mod's log, where it writes one, names the file it read.
- When the mod starts and finds no `Defaults.ini`, it creates one holding the built-in values, unless Windows runs the game as a packaged app, or the game runs on Linux or macOS without Wine or Proton. The mod never changes `Defaults.ini` after that.

### Changed

- Settings move to `BepInEx\config\CameraUnlock.ini`. Earlier versions of the mod kept these settings in `com.cameraunlock.pathologic2.headtracking.cfg`, in the same folder. The first time this version starts and finds no `CameraUnlock.ini`, it reads your settings from `com.cameraunlock.pathologic2.headtracking.cfg` and writes them into `CameraUnlock.ini`. It never changes `com.cameraunlock.pathologic2.headtracking.cfg`, and does not read it again while `CameraUnlock.ini` exists.
- BepInEx's ConfigurationManager no longer lists these settings. Edit `BepInEx\config\CameraUnlock.ini` with any text editor.
- A setting that the defaults the README shows set to `default` is written as `default` when you never changed it from the default earlier versions used, because `com.cameraunlock.pathologic2.headtracking.cfg` does not hold it or holds that default. It then follows `Defaults.ini`, so it takes the value `Defaults.ini` gives it, or the built-in value where `Defaults.ini` gives none, which can differ from the default earlier versions used. A setting you changed is written with the value imported for it, or as `default` where that value equals its default at that start.
- `RotationEnabled` and `PositionEnabled` are one setting here, the tracking mode, so both are written as `default` or neither is.
- Comments, and keys the mod never read, are not carried over. Nor are these, where your old file had them:
  - A sensitivity, scale, deadzone, response curve or axis inversion you changed from its default. Set these in your tracker instead.
  - Reticle settings, and a key that toggled the reticle.
  - The setting for a feature that earlier versions shipped switched off while it was untested. It now follows the mod's default.
  - A neck pivot distance you changed from its default. The neck pivot is not a setting now.
  - A hotkey set to Ctrl, Shift or Alt on its own. That key goes down before the key of any chord made with it, so the hotkey is left unbound, and it keeps its Ctrl+Shift chord where it has one.
  - A hotkey set to a number that is not a key code Unity names. The hotkey is left unbound, the log says so, and it keeps its Ctrl+Shift chord.
- An older version of the mod reads `com.cameraunlock.pathologic2.headtracking.cfg` and never reads `CameraUnlock.ini`, so a setting you change after updating is not in `com.cameraunlock.pathologic2.headtracking.cfg`.
- Deleting only `CameraUnlock.ini` makes the next start read `com.cameraunlock.pathologic2.headtracking.cfg` again. To go back to the defaults, replace everything in `CameraUnlock.ini` with the defaults the README shows. Every setting they set to `default` then follows `Defaults.ini`.
- Hotkeys are written as key names, and each hotkey lists every key that triggers it, the Ctrl+Shift chord included: `ToggleKey=End, Ctrl+Shift+Y`.
- A hotkey bound to a plain key no longer fires while Ctrl and Shift are both held, so Ctrl+Shift with that key reaches only a binding that names the chord.
- On Linux and macOS without Wine or Proton, this version reads its settings and saves none: it creates no `CameraUnlock.ini`, reads your settings from `com.cameraunlock.pathologic2.headtracking.cfg` again at every start while there is no `CameraUnlock.ini`, and a change made in game lasts until the game closes.
- The tracking mode (`Page Up` / `Ctrl+Shift+G`) and the yaw mode (`Page Down` / `Ctrl+Shift+H`) are saved to `CameraUnlock.ini` the moment you change them, so the game starts in them next time. Turning head tracking on or off with `End` still lasts until the game closes.
- The lean wall check (`CollisionEnabled`, now under `[Position]`) is on by default. Earlier versions shipped it off because it had not been seen stopping a lean against a real wall in this game, and that has still not been checked in game.
- The aim dot is always drawn. It still steps aside while the game's interaction prompt is on screen.
- The settings are renamed and regrouped: `[General] EnabledOnStartup` is `EnableOnStartup`, `[Network] UDPPort` is `UdpPort`, `[Keybindings]` is `[Hotkeys]`, the collision settings sit under `[Position]` (with `CollisionLayers`), the notification switches under `[Notifications]`, and `PositionLimitY` is split into `PositionLimitY` (up) and `PositionLimitYDown` (down), both imported from the one old value.

### Removed

- The key that toggled the reticle, and the reticle settings.
- The neck pivot settings. A distance you changed from the default is not carried over.
- The sensitivity, scale, deadzone, response curve and axis inversion settings. Set these in your tracker app instead.
- With these settings at their shipped defaults the camera moves as it did before.

## [0.0.0] - 2026-09-17

### Added
- Initial release. 6DOF head tracking for Pathologic 2 over the OpenTrack UDP
  protocol: your head moves the view while the mouse or controller keeps aiming.
- Added decoupled look and aim: weapons and interactions follow the mouse or
  controller, not the head-tracked view.
- Added positional lean, peek and duck alongside yaw, pitch and roll.
- Added an interaction prompt that follows your aim, so it sits on whatever the
  aim line points at rather than under wherever your head is looking.
