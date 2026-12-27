# Settings, sound and saved progress: plan

**Goal:** a Settings screen (music volume, sound volume, reset progress), real audio files, and progress that survives closing the app.

**Architecture:** one `Sounds` object holds two `AudioSource`s and lives through scene reloads. `Game` keeps the level in
`PlayerPrefs` instead of a static. `Settings` is one more screen that `Game.Show` switches to, laid out by the existing `Menu`.

**Spec:** `docs/superpowers/specs/2026-12-28-settings-audio-design.md`

## Constraints

- Unity 2022.3.62f2, C# 9, no new packages, no namespaces, comments only for the why (match the existing scripts).
- Sounds are files. Nothing is synthesised at run time.
- `PlayerPrefs` keys: `Level` (int, default 0), `Music volume` (float, default 0.6), `Sound volume` (float, default 1).
- No `.meta` files by hand; Unity makes them.

## Review focus

- A saved level beyond the end of `levels` (a later version has fewer levels): clamp to the last one.
- App closed on the level complete screen: the next level is already saved.
- Reset tapped once, Settings left and opened again: it must ask again.
- Settings opened from Pause: Back returns to Pause and the board stays as it was.
- Music must not restart or double when the scene reloads.

## Task 1: audio files (AGY)

Create in `Assets/Audio/`: `Music.ogg` (stereo, 44.1 kHz) and mono 16-bit 44.1 kHz `.wav` files
`Tap`, `Slide`, `Sink`, `Key`, `Lock`, `Cheer`, `Button`, `Door`, `Win`.

- Music: 60 to 100 s, calm and warm, loops without a gap or click, about -20 LUFS, peak below -1 dBFS.
- Effects: soft wood and bell character, start within 5 ms, end in silence, peak -3 to -9 dBFS, no DC offset.
  Tap up to 0.12 s, Slide up to 0.25 s, Win up to 2 s, the others up to 1 s.
- The script that makes them stays outside the repository.

## Task 2: scripts and tests (Codex)

**Create `Assets/Scripts/Sounds.cs`**
- `public enum Sound { Tap, Slide, Sink, Key, Lock, Cheer, Button, Door, Win }`
- `public class Sounds : MonoBehaviour`: serialized `AudioSource music, effects;` and `AudioClip[] clips` in the order of `Sound`.
- `public static float MusicVolume { get; set; }`, `public static float EffectsVolume { get; set; }`: read and write `PlayerPrefs`
  and apply to the source of the living instance.
- `public static void Play(Sound sound)`: `PlayOneShot`; does nothing without an instance.
- First instance: `DontDestroyOnLoad`. A later one destroys its own GameObject and leaves the first alone.

**Create `Assets/Scripts/TapSound.cs`**: `IPointerClickHandler` that plays `Sound.Tap`. Goes on the button prefabs.

**Create `Assets/Scripts/Settings.cs`**: serialized `Game game; Slider music, effects; TMP_Text resetLabel;`
- `OnEnable`: sliders show the stored volumes without firing events; the reset label reads `Reset progress`.
- `public void SetMusic(float)`, `public void SetEffects(float)`. The second plays `Sound.Tap` at most every 0.15 s, so the player hears the level.
- `public void ResetProgress()`: first call changes the label to `Tap again to reset`, second calls `game.ResetProgress()`.
- `OnDisable`: `PlayerPrefs.Save()`.

**Modify `Assets/Scripts/Menu.cs`**: `items` becomes `Selectable[]`, so sliders can be items too.

**Modify `Assets/Scripts/Game.cs`**
- Serialized `GameObject settings`, included in `Show`.
- `current` is an instance field read in `Start` from `Level`, clamped to the levels there are. `Load` and winning store it.
  Winning stores what `GoHome` would load, so both share one expression.
- `public void OpenSettings()`, `public void CloseSettings()` (back to where it was opened), `public void ResetProgress()` (delete `Level`, home at level 1).
- Escape on the settings screen closes it.
- Winning plays `Sound.Win`.

**Modify `Assets/Scripts/Board.cs`, `SlidingGrid.cs`**: `Slide` when a drag finds its path, `Sink`, `Key`, `Lock`, `Cheer`, `Button`
when each coroutine begins, `Door` when the guy leaves.

**Tests in `Assets/Tests/PlayMode/GameTests.cs`** (scene names from Task 3; `PlayerPrefs` keys saved before and restored after each test)
- `WinningIsRememberedAfterTheAppCloses`: win a small map on level 1, reload the scene, `Level` is 1 and the board shows level 2.
- `SavedLevelBeyondTheLastOneIsClamped`: `Level` = 999, reload, home opens on the last level without errors.
- `ResetAsksTwiceThenGoesBackToTheFirstLevel`: one tap keeps `Level`; leaving and returning asks again; two taps clear it and show Home; volumes unchanged.
- `SettingsReturnToWhereTheyWereOpened`: from Home and from Pause.
- `VolumesAreAppliedAndKept`: moving the sliders sets both sources; the values survive a scene reload.
- `MusicPlaysOnWhenTheSceneReloads`: same single `Sounds` instance, music still playing and looping.
- `EverySoundHasAClip`: `clips` has one non-null entry for every `Sound`.

## Task 3: scene, prefabs, integration (Claude)

Names the tests rely on:
- `UI/Settings/Safe area/Menu` with `Music` and `Sounds` (Slider), `Reset progress` and `Back` (Button), `Marker`.
- `Settings` button in `UI/Home/Safe area/Menu` and `UI/Pause menu/Safe area/Menu`.
- Root object `Sounds`.

Wire the scene, add `TapSound` to the button prefabs, set the music to stream, look at every screen, run all tests.

## Task 4: cross review

Codex reviews the audio files with measurements, AGY reviews the script diff. Claude decides on each finding.
