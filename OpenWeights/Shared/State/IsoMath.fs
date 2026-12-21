namespace OpenWeights.State

open System
open System.Numerics
open Mibo.Layout

[<Struct>]
type CellBounds = {
  MinX: int
  MaxX: int
  MinY: int
  MaxY: int
}

/// Pure 2:1 isometric projection, camera culling, and obstacle helpers.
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

  /// Converts a world-space direction into normalized 2:1 isometric screen space.
  let inline worldDirToScreenDir(worldDir: Vector2) : Vector2 =
    if worldDir.LengthSquared() <= 0.0001f then
      Vector2.Zero
    else
      let raw =
        Vector2(
          (worldDir.X - worldDir.Y) * TileHalfWidth,
          (worldDir.X + worldDir.Y) * TileHalfHeight
        )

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

  /// Computes the tight grid cell rectangle visible inside the camera viewport,
  /// padded by 2 cells so tall prisms and diamond edges never pop in/out.
  let visibleCellBounds
    (
      camPos: Vector2,
      viewportCenter: Vector2,
      viewWidth: float32,
      viewHeight: float32,
      arenaWidth: int,
      arenaHeight: int
    ) : CellBounds =
    let c0 = screenToWorld(Vector2(0f, 0f), camPos, viewportCenter)
    let c1 = screenToWorld(Vector2(viewWidth, 0f), camPos, viewportCenter)
    let c2 = screenToWorld(Vector2(0f, viewHeight), camPos, viewportCenter)

    let c3 =
      screenToWorld(Vector2(viewWidth, viewHeight), camPos, viewportCenter)

    let minXf = min (min c0.X c1.X) (min c2.X c3.X)
    let maxXf = max (max c0.X c1.X) (max c2.X c3.X)
    let minYf = min (min c0.Y c1.Y) (min c2.Y c3.Y)
    let maxYf = max (max c0.Y c1.Y) (max c2.Y c3.Y)

    {
      MinX = Math.Clamp(int(MathF.Floor minXf) - 2, 0, max 0 (arenaWidth - 1))
      MaxX = Math.Clamp(int(MathF.Ceiling maxXf) + 2, 0, max 0 (arenaWidth - 1))
      MinY = Math.Clamp(int(MathF.Floor minYf) - 2, 0, max 0 (arenaHeight - 1))
      MaxY =
        Math.Clamp(int(MathF.Ceiling maxYf) + 2, 0, max 0 (arenaHeight - 1))
    }

  /// Fast screen-space frustum check for culling off-screen entities/FX.
  let isPointVisible
    (
      worldPos: Vector2,
      camPos: Vector2,
      viewportCenter: Vector2,
      viewWidth: float32,
      viewHeight: float32,
      padPx: float32
    ) : bool =
    let sp = worldToScreen(worldPos, camPos, viewportCenter)

    sp.X >= -padPx
    && sp.X <= viewWidth + padPx
    && sp.Y >= -padPx
    && sp.Y <= viewHeight + padPx

  let isBlockingTile(tile: StageTile) : bool =
    match tile with
    | Pillar
    | BarrierStrip -> true
    | _ -> false

  /// Pushes a circular actor cleanly out of neighboring Pillar / BarrierStrip
  /// cells so both heroes and enemies slide smoothly around real arena cover.
  let resolveObstacles
    (pos: Vector2, radius: float32, arena: CellGrid2D<StageTile>)
    : Vector2 =
    let mutable px = pos.X
    let mutable py = pos.Y
    let minCx = max 0 (int(MathF.Floor(px - radius - 1f)))
    let maxCx = min (arena.Width - 1) (int(MathF.Floor(px + radius + 1f)))
    let minCy = max 0 (int(MathF.Floor(py - radius - 1f)))
    let maxCy = min (arena.Height - 1) (int(MathF.Floor(py + radius + 1f)))

    for cy in minCy..maxCy do
      for cx in minCx..maxCx do
        match CellGrid2D.get cx cy arena with
        | ValueSome t when isBlockingTile t ->
          let nearestX = Math.Clamp(px, float32 cx, float32(cx + 1))
          let nearestY = Math.Clamp(py, float32 cy, float32(cy + 1))
          let dx = px - nearestX
          let dy = py - nearestY
          let dSq = dx * dx + dy * dy

          if dSq < radius * radius then
            if dSq > 0.00001f then
              let d = MathF.Sqrt dSq
              let push = radius - d
              px <- px + (dx / d) * push
              py <- py + (dy / d) * push
            else
              // Inside cell center: push out along nearest face.
              let left = px - float32 cx
              let right = float32(cx + 1) - px
              let top = py - float32 cy
              let bottom = float32(cy + 1) - py
              let m = min (min left right) (min top bottom)

              if m = left then px <- float32 cx - radius
              elif m = right then px <- float32(cx + 1) + radius
              elif m = top then py <- float32 cy - radius
              else py <- float32(cy + 1) + radius
        | _ -> ()

    Vector2(px, py)
