namespace OpenWeights.State

open System
open System.Numerics

/// Pure 2:1 isometric projection and depth-sorting helpers.
/// World coordinates live in tile units (0..Width, 0..Height) so movement,
/// collision, and KDL cell landmarks share one coordinate system.
module IsoMath =

  [<Literal>]
  let TileHalfWidth = 36f

  [<Literal>]
  let TileHalfHeight = 18f

  /// Converts world tile coordinates to isometric screen offsets relative to
  /// the camera target.
  let inline worldToIsoOffset(worldPos: Vector2, camPos: Vector2) : Vector2 =
    let dx = worldPos.X - camPos.X
    let dy = worldPos.Y - camPos.Y
    Vector2((dx - dy) * TileHalfWidth, (dx + dy) * TileHalfHeight)

  /// Projects a world position to final screen pixels.
  let inline worldToScreen
    (worldPos: Vector2, camPos: Vector2, viewportCenter: Vector2)
    : Vector2 =
    viewportCenter + worldToIsoOffset(worldPos, camPos)

  /// Unprojects a screen pixel back into world tile coordinates (inverse 2:1 iso).
  let inline screenToWorld
    (screenPos: Vector2, camPos: Vector2, viewportCenter: Vector2)
    : Vector2 =
    let ox = screenPos.X - viewportCenter.X
    let oy = screenPos.Y - viewportCenter.Y
    let dx = 0.5f * (ox / TileHalfWidth + oy / TileHalfHeight)
    let dy = 0.5f * (oy / TileHalfHeight - ox / TileHalfWidth)
    Vector2(camPos.X + dx, camPos.Y + dy)

  /// Converts a normalized screen-space direction (e.g. Arrow/WASD keys) into
  /// the matching isometric world direction so pressing Right moves right on screen.
  let inline screenDirToWorldDir(screenDir: Vector2) : Vector2 =
    if screenDir.LengthSquared() <= 0.0001f then
      Vector2.Zero
    else
      let raw = Vector2(screenDir.X + screenDir.Y, screenDir.Y - screenDir.X)
      Vector2.Normalize raw

  /// Clamps a world position inside the playable arena floor bounds.
  let inline clampToArena
    (worldPos: Vector2, arenaSize: Vector2, margin: float32)
    : Vector2 =
    let maxX = max margin (arenaSize.X - margin)
    let maxY = max margin (arenaSize.Y - margin)

    Vector2(
      Math.Clamp(worldPos.X, margin, maxX),
      Math.Clamp(worldPos.Y, margin, maxY)
    )

  /// Painter's-algorithm depth key: larger values are drawn closer to the camera.
  let inline depthOf(worldPos: Vector2) : float32 = worldPos.X + worldPos.Y

  /// Returns the screen-space center of an integer grid cell.
  let inline cellCenter(cell: struct (int * int)) : Vector2 =
    let struct (cx, cy) = cell
    Vector2(float32 cx + 0.5f, float32 cy + 0.5f)
