namespace OpenWeights.State

open System.Numerics

/// Pure 2:1 isometric projection and depth-sorting helpers.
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

  val inline clampToArena:
    worldPos: Vector2 * arenaSize: Vector2 * margin: float32 -> Vector2

  val inline depthOf: worldPos: Vector2 -> float32

  val inline cellCenter: cell: struct (int * int) -> Vector2
