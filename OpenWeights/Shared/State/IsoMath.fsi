namespace OpenWeights.State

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
module IsoMath =

  [<Literal>]
  val TileHalfWidth: float32 = 36f

  [<Literal>]
  val TileHalfHeight: float32 = 18f

  val inline worldToIsoOffset: worldPos: Vector2 * camPos: Vector2 -> Vector2

  val inline worldToScreen:
    worldPos: Vector2 * camPos: Vector2 * viewportCenter: Vector2 -> Vector2

  val inline screenToWorld:
    screenPos: Vector2 * camPos: Vector2 * viewportCenter: Vector2 -> Vector2

  val inline screenDirToWorldDir: screenDir: Vector2 -> Vector2

  val inline worldDirToScreenDir: worldDir: Vector2 -> Vector2

  val inline clampToArena:
    worldPos: Vector2 * arenaSize: Vector2 * margin: float32 -> Vector2

  val inline depthOf: worldPos: Vector2 -> float32

  val inline cellCenter: cell: struct (int * int) -> Vector2

  val visibleCellBounds:
    camPos: Vector2 *
    viewportCenter: Vector2 *
    viewWidth: float32 *
    viewHeight: float32 *
    arenaWidth: int *
    arenaHeight: int ->
      CellBounds

  val isPointVisible:
    worldPos: Vector2 *
    camPos: Vector2 *
    viewportCenter: Vector2 *
    viewWidth: float32 *
    viewHeight: float32 *
    padPx: float32 ->
      bool

  val resolveObstacles:
    pos: Vector2 * radius: float32 * arena: CellGrid2D<StageTile> -> Vector2
