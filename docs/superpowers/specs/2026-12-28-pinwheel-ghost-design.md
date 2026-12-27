# Pinwheel, ghost and softer tiles

Approved in chat on 2026-12-28. Taken from `pinwheel_ghost_mechanism.mp4`.

## Rules

| Map | What it is | Rule |
| --- | --- | --- |
| `P` `p` | Pinwheel, starting all the way up or down. At most one. | Fills its cell like a wall. Has a height from 0 (down) to 3 (up). |
| `s` `S` | Stone, plain or carrying a key | An ordinary tile while the height is 3. At any other height it is raised: a wall, and what stands on it is out of reach. |
| `*` | Button | Held down while the guy or the ghost stands on it. Things on perches (`K F ^`) still come down for good on the first press. |
| `g` | Gate, a stone that belongs to the button | An ordinary tile while the button is held down, raised otherwise. |
| `&` | Ghost. At most one. | Rides on its tile like the guy. Presses buttons, nothing else: no keys, locks, friends or door. |

- **Turning.** A lane that slides `n` cells past the pinwheel changes its height by `n * SlidePath.Spin(path, closed, hub)`, kept between 0 and 3. Only the net number of cells counts, from where the lane was before the drag. At either end the lane slides on and the pinwheel stays.
- **When stones move.** The grid changes when the slide has ended. A stone that is not in the sliding lane already follows the pinwheel during the drag.
- **What a stone carries.** Everything on the tile in that cell goes up with it, also the guy or the ghost, and comes down again unchanged. Someone on a raised stone reaches nothing and presses nothing.
- **Glass.** A label like the keys, not a button. Shown at the top right in every level with a ghost, and only there. The keys move left to make room.
- The ghost wears the guy's outfit.

## Tiles while sliding

- The whole lane turns round together, once, when it starts to move, and stays round until it has stopped.
- Two neighbours that come closer than one cell (at a corner) press flat against each other, with a thin gap, and get a little wider.
- When the lane has stopped, the tiles snap back to diamonds with a small overshoot.

## Levels

9 pinwheel, 10 ghost and glass, 11 to 13 mix both with keys, locks, friends and shapes. Each has its own colours, and the level check proves it can be solved.

## Not included

More than one pinwheel, ghost or button; tapping the glass; the guy holding a petal with their hand as in the video.
