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
  member ProjectilesSnapshot: cval<ProjectileView[]>
  member BeamsSnapshot: cval<BeamArcView[]>

module Projectiles =

  [<Literal>]
  val AttackRange: float32 = 9.5f

  [<Literal>]
  val MaxProjectiles: int = 96

  val init: unit -> ProjectilesModel

  val clear: model: ProjectilesModel -> unit

  val fireManualVolley:
    args: ManualVolleyArgs * query: SwarmQuery * model: ProjectilesModel -> unit

  val firedHeroes: model: ProjectilesModel -> ResizeArray<LanguageId>

  val tick:
    args: ProjectileTickArgs * query: SwarmQuery * model: ProjectilesModel ->
      ProjectileHit list
