namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open Mibo.Layout
open OpenWeights.State

[<Struct>]
type MovementTickArgs = {
  Dt: float32
  Elapsed: float32
  ArenaSize: Vector2
  ArenaGrid: CellGrid2D<StageTile>
  NearestThreat: Vector2 voption
  NearestShard: Vector2 voption
  NearestHazard: Vector2 voption
  MoveSpeedMultiplier: float32
  FetchAllShards: bool
}

type PartyMovementModel =
  new:
    ?position: Vector2 * ?cameraPos: Vector2 * ?mode: ControlMode ->
      PartyMovementModel

  member Position: cval<Vector2>
  member CameraPos: cval<Vector2>
  member Facing: cval<float32>
  member MoveScreenDir: cval<Vector2>
  member MoveTarget: cval<Vector2 voption>
  member HeldScreenDir: cval<Vector2>
  member IdleTimer: cval<float32>
  member Mode: cval<ControlMode>
  member WalkPhase: cval<float32>
  member IsMoving: cval<bool>

module PartyMovement =

  [<Literal>]
  val MoveSpeed: float32 = 4.4f

  [<Literal>]
  val AutoSpeed: float32 = 2.6f

  [<Literal>]
  val AutoMoveDelay: float32 = 2.5f

  [<Literal>]
  val ArenaMargin: float32 = 1.65f

  [<Literal>]
  val ArrivalRadius: float32 = 0.14f

  val init: layout: ArenaLayout -> PartyMovementModel

  val resetForLayout: layout: ArenaLayout * model: PartyMovementModel -> unit

  val setHeldScreenDir: dir: Vector2 * model: PartyMovementModel -> unit

  val setMoveTarget:
    worldPos: Vector2 * arenaSize: Vector2 * model: PartyMovementModel -> unit

  val toggleMode: model: PartyMovementModel -> ControlMode

  val tick: args: MovementTickArgs * model: PartyMovementModel -> unit
