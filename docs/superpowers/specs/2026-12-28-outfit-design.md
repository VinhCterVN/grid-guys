# Outfits for the guy

Approved 2026-12-28.

## What the player gets

- **Outfit** in the Home menu, between Play and Settings. Continue and the Android back button return Home.
- Three rows of arrows, face, shirt and legs, around the guy on a rough-edged panel. Arrows wrap around, turn to the
  main colour while touched and make the tap sound. The guy bounces on every change.
- Five choices each, the first is his look so far:
  - Face: smile, sunglasses with beard, moustache, sleepy, surprised
  - Shirt: plain, ragged cape, striped, buttoned coat, dungarees
  - Legs: plain, rolled trousers with bare feet, boots, striped socks, sneakers
- He wears it in every level. Friends keep their own look, his leaf stays.
- The outfit is kept when the app closes. Reset progress does not touch it.

## Approaches

- **The real guy in front of a second camera, drawn into a texture (chosen).** What you pick is what you get.
- Flat pictures on the screen: easier to draw, but every item is made twice and the two drift apart.

## Parts and names

`PlayerPrefs` keys, all int, default 0: `Outfit face`, `Outfit shirt`, `Outfit legs`.

**`Assets/Scripts/Outfit.cs`**, on the Guy prefab. Every choice is a child object with its own mesh and materials, and
exactly one child of each group is active. So a new choice is a new child and nothing else.
- `public enum OutfitPart { Face, Shirt, Legs }`
- Serialized `Transform faces, shirts, leftLegs, rightLegs;`
- `public void Change(OutfitPart part, int step)`: next or previous, wraps around, saves, shows it.
- Shows the saved outfit in `Awake`. A saved number beyond the choices there are falls back to the first one.

**`Assets/Scripts/Wardrobe.cs`**, on the Outfit screen.
- Serialized `GameObject stage; Outfit outfit; Camera cam;` and an `AnimationCurve bounce` with `float bounceTime`.
- Switches the stage on and off with the screen. Gives the camera the panel's colour, `Palette.Current[PaletteColor.Accent]`.
- `public void Next(int part)`, `public void Previous(int part)`, called by the arrows.

**`Assets/Scripts/Arrow.cs`**, on every arrow: main colour and a little bigger while the finger is on it.

**`Assets/Scripts/Game.cs`**: serialized `GameObject outfit`, `OpenOutfit()`, `CloseOutfit()`, back button.

**Guy prefab**: `Body/Faces/*`, `Body/Shirts/*`, `Left leg/*`, `Right leg/*`; `Body/Stem` and `Body/Leaves` stay.

**Scene**
- `UI/Outfit` with `Safe area/Face previous`, `Face next`, `Shirt previous`, `Shirt next`, `Legs previous`, `Legs next`, `Continue`.
- `Outfit` button in `UI/Home/Safe area/Menu`.
- Root object `Outfit stage`, switched off, with `Guy` (the prefab) and `Camera`.

## Work split

Codex: scripts and tests. Claude: meshes, prefab, scene, pictures, test run. AGY: review of the code.
