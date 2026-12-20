namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type DebuffTickArgs = {
  Dt: float32
  PartyPos: Vector2
  ArenaSize: Vector2
  Stage: StageDef
  BossAlive: bool
}

[<Sealed>]
type DebuffsModel =
  new: unit -> DebuffsModel
  member DrainPerSec: cval<float<Stamina / Seconds>>
  member MoveSpeedMultiplier: cval<float32>
  member ActiveDebuffName: cval<string voption>
  member HazardsSnapshot: cval<HazardZoneView[]>

module Debuffs =
  val labelOf: kind: DebuffKind -> string
  val rgbOf: kind: DebuffKind -> struct (byte * byte * byte)
  val init: unit -> DebuffsModel
  val clear: model: DebuffsModel -> unit
  val tick: args: DebuffTickArgs * model: DebuffsModel -> DebuffEvent list

  val tryFindNearestHazardPos:
    partyPos: Vector2 * maxDist: float32 * model: DebuffsModel ->
      Vector2 voption
