# Kaelo exploration sprites

Source: `/home/ivan-pc/Documents/Codex/2026-09-20/apri-krita-e-usa-l-immagine/outputs`.
The original PNG cells are copied unchanged. Krita sources and preview sheets remain in that folder.

- Four updated idle sprites from `idle_coerente_walk`, replacing the initial idle art.
- Eight walk directions: front, back, right, left and four diagonals from `walk_diagonale`.
- Three walk frames per direction, played as 1, 2, 3, 2.
- Dedicated diagonal idle sprites from `idle_diagonale` replace the stationary walk frames.
- Four-direction action poses: inspection, pickup, hurt and kneeling, from `ispezione`, `pickup`, `hurt`, `inginocchiato`.
- Walk cycle: 0.72 seconds. Run reuses walk at 0.43 seconds per cycle in all eight directions, by design.
- Import: 64 x 64 pixels, 32 pixels per unit, Point filtering, no compression or mipmaps.
- Pivot: (32, 4) pixels, aligned to the common foot baseline. The spear is part of the sprite.
- No procedural bob or horizontal mirroring is applied to these sprites.

Edit `Assets/GameData/Characters/KaeloExplorationAnimations.asset` in the Inspector to replace
idle sprites, walk/run frame lists and cycle durations. Run lists are optional and fall back to walk.
The profile is assigned to `Sprite Visual` on `Assets/Prefabs/Gameplay/Player.prefab`, shared by
CheatRoom and the four Chapter 1 scenes. Portraits and combat visuals use separate assets.
`DIVINIUM > Gameplay > Configure Kaelo Exploration Sprites` restores the supplied import settings
and idle/walk references; it clears separate run lists to use accelerated walking and preserves cycle durations.

Successful pickups show the pickup pose. Examining points of interest or discovering clues shows
the inspection pose. These visual poses last 0.65 gameplay seconds, pause with the world and
yield immediately to movement. Failed or full-inventory pickups do not play the collection pose.
No new movement restriction or crouch input is added.

Narrative scripts can call `PlayerSpritePresenter.PlayPose(pose, duration, worldFacing)` for
`Hurt` or `Kneel`, and `ClearPose()` to return to locomotion. These poses are configured but do
not invent a damage event or a story beat. Diagonal action views use the corresponding front/back
pose until dedicated artwork exists. These are single poses, not multi-frame action cycles.

Character reference consulted: Character Bible IT v2.4.1 (18 September 2026), Kaelo profile,
pages 5-6. This integration does not implement the unrelated rule changes in the updated Bibles.

## Verification in Unity

Run `KaeloSpriteTests` in the Edit Mode Test Runner, then the existing
`DIVINIUM > Gameplay > Run Prototype Play Mode Smoke Test`.
In CheatRoom, check W/A/S/D, diagonal movement, stopping, Shift, pause/resume,
the close and top-down camera zones, and the camera occlusion station.
Check that feet remain anchored, left/right do not mirror the spear, idle retains facing,
and animation freezes with gameplay. Load a Chapter 1 scene to verify the same shared prefab.
