# Settings, sound and saved progress

Approved 2026-12-28.

## Intent

Players can set the music and sound effect volume and start over. The game has no sound and saves nothing
today (`Game.current` is a static that dies with the app), so this adds both.

## What the player gets

- **Settings** in the Home and Pause menus, same look as those menus: music volume, sound volume, Reset progress, Back.
- Back and the Android back button return to the screen it was opened from.
- **Reset progress** asks for a second tap, then goes Home at level 1. The volumes stay as they are.
- The level reached and both volumes survive closing the app (`PlayerPrefs`).
- One calm looping music track that plays on when a level restarts.
- Sounds: button tap, tile slide, shape sinking, key, lock, friend cheering, floor button, door, level complete.

## Constraints

- Sounds are real audio files in `Assets/Audio/` (music `.ogg`, effects `.wav`). The game only plays them;
  nothing is synthesised at run time.
- Unity 2022.3.62f2, no new packages.

## Approaches

- **Two audio sources, each with its own volume (chosen).** Nothing to set up beyond the sources.
- AudioMixer with two groups: extra asset, decibel conversion and exposed parameters. Worth it only with effects
  or many channels.

## Not included

Mute switches, a level picker, several music tracks, saving the state inside a level.

## Work split

AGY makes the audio files, Codex the scripts and tests, Claude the scene, integration and the Unity test run.
Codex and AGY review each other's part.
