namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type ProjectileTickArgs = {
  Dt: float32
  PartyPos: Vector2
  MoveScreenDir: Vector2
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
  member HeroFacingsSnapshot: cval<Vector2[]>
  member HeroAttackPulsesSnapshot: cval<float32[]>

module Projectiles =

  [<Literal>]
  val AttackRange: float32 = 9.5f

  [<Literal>]
  val MaxProjectiles: int = 96

  val formationOffsets: Vector2[]

  val slotOf: lang: LanguageId -> int

  val init: unit -> ProjectilesModel

  val clear: model: ProjectilesModel -> unit

  val fireManualVolley:
    args: ManualVolleyArgs * query: SwarmQuery * model: ProjectilesModel -> unit

  val firedHeroes: model: ProjectilesModel -> ResizeArray<LanguageId>

  val tick:
    args: ProjectileTickArgs * query: SwarmQuery * model: ProjectilesModel ->
      ProjectileHit list
