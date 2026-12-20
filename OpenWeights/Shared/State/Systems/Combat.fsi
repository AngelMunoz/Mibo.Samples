namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type CombatTickArgs = {
  Dt: float<Seconds>
  Dps: float<Damage / Seconds>
  Stage: StageDef
}

type CombatModel =
  new: unit -> CombatModel
  member StageIndex: cval<int<StageIdx>> with get, set
  member EnemyHp: cval<float<Damage>> with get, set
  member EnemyMaxHp: cval<float<Damage>> with get, set
  member KillsInStage: cval<int> with get, set
  member TotalKills: cval<int> with get, set
  member BarrierBroken: cval<bool> with get, set
  member HitFlash: cval<float32> with get, set
  member AttackPulse: cval<float32> with get, set

module Combat =

  val init: initialStage: StageDef -> CombatModel

  val tick: args: CombatTickArgs * model: CombatModel -> CombatEvent list

  val applyManualStrike:
    clickDamage: float<Damage> * stage: StageDef * model: CombatModel ->
      CombatEvent list

  val tryAdvanceStage: model: CombatModel -> CombatEvent list
