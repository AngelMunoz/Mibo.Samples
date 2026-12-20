namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type ProjectileTickArgs = {
  Dt: float32
  PartyPos: Vector2
  ActiveHeroes: LanguageDef[]
  ClickPower: float<Damage>
  TotalDps: float<Damage / Seconds>
  ArenaSize: Vector2
  Stage: StageDef
}

[<Struct>]
type ManualVolleyArgs = {
  Origin: Vector2
  ClickPower: float<Damage>
}

type ProjectilesModel =
  new: unit -> ProjectilesModel
  member ProjectilesSnapshot: cval<ProjectileView[]> with get, set
  member BeamsSnapshot: cval<BeamArcView[]> with get, set

module Projectiles =

  [<Literal>]
  val AttackRange: float32 = 9.5f

  [<Literal>]
  val MaxProjectiles: int = 96

  val init: unit -> ProjectilesModel

  val clear: model: ProjectilesModel -> unit

  val fireManualVolley:
    args: ManualVolleyArgs * swarms: SwarmsModel * model: ProjectilesModel ->
      unit

  val tick:
    args: ProjectileTickArgs * swarms: SwarmsModel * model: ProjectilesModel ->
      SwarmEvent list
