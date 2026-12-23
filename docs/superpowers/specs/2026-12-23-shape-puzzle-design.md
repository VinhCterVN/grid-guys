# Portrait shape puzzle: design

**Goal:** a basic portrait mobile puzzle in the style of the reference screenshot. Drag lines of tiles to bring a block, a cylinder and a wedge to their matching holes.

**Rules**
- `SlidePath` (Assets/Scripts/SlidingGrid.cs) decides which tiles move. Its rules do not change.
- Shapes ride on tiles. Holes are fixed to the board.
- When a slide stops with a shape on its matching hole, the shape sinks and stays. A wrong shape does nothing. All sunk = win.

**Look:** isometric camera, tall crop of diamond tiles, grainy two-colour shading, raised islands with hospital props as obstacles.

**Level config:** one `LevelConfig` asset per level: map, props, palette. The level 1 map is new; the map in `SlidingGrid.cs` belongs to another level.

**Screens:** home, pause (resume, restart, home), level complete.

**Approaches:** 3D meshes (chosen: sinking, depth and recolouring come for free; first made in code, now saved as assets and prefabs) or flat sprites (simpler art, but sinking and overlap need masks and manual sorting). No 3D plugin is needed.

**Check:** an editor menu item proves every level can be solved.

**Left out:** sound, saved progress, more levels.
