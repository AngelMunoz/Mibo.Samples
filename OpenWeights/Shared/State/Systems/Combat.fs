namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type CombatTickArgs = {
  Dt: float<Seconds>
  Dps: float<Damage / Seconds>
  Stage: StageDef
}

type CombatModel() =
  member val StageIndex = CVal.create 0<StageIdx> with get, set
  member val EnemyHp = CVal.create 35.0<Damage> with get, set
  member val EnemyMaxHp = CVal.create 35.0<Damage> with get, set
  member val KillsInStage = CVal.create 0 with get, set
  member val TotalKills = CVal.create 0 with get, set
  member val BarrierBroken = CVal.create false with get, set
  member val HitFlash = CVal.create 0f with get, set
  member val AttackPulse = CVal.create 0f with get, set

module Combat =

  let init(initialStage: StageDef) : CombatModel =
    let model = CombatModel()
    model.StageIndex.Set initialStage.Index
    model.EnemyHp.Set initialStage.BaseEnemyHp
    model.EnemyMaxHp.Set initialStage.BaseEnemyHp
    model

  let applyDamage
    (damage: float<Damage>, stage: StageDef, model: CombatModel)
    : CombatEvent list =
    if damage <= 0.0<Damage> then
      []
    else
      let remaining = AVal.getValue model.EnemyHp - damage

      if remaining <= 0.0<Damage> then
        let kills = AVal.getValue model.KillsInStage + 1
        let totalKills = AVal.getValue model.TotalKills + 1
        let maxHp = stage.BaseEnemyHp

        model.KillsInStage.UpdateTo kills |> ignore
        model.TotalKills.UpdateTo totalKills |> ignore
        model.EnemyMaxHp.UpdateTo maxHp |> ignore
        model.EnemyHp.UpdateTo maxHp |> ignore
        model.HitFlash.UpdateTo 1f |> ignore

        let newlyReady =
          kills >= stage.KillsToBreakthrough
          && not(AVal.getValue model.BarrierBroken)

        if newlyReady then
          model.BarrierBroken.UpdateTo true |> ignore

          [
            EnemyDefeated(stage.TokenReward, kills)
            StageBarrierReady stage.Index
          ]
        else
          [ EnemyDefeated(stage.TokenReward, kills) ]
      else
        model.EnemyHp.UpdateTo remaining |> ignore
        []

  let tick(args: CombatTickArgs, model: CombatModel) : CombatEvent list =
    let dtSec = float32(float args.Dt)
    let flash = max 0f (AVal.getValue model.HitFlash - dtSec * 3.5f)
    let pulse = max 0f (AVal.getValue model.AttackPulse - dtSec * 4.0f)

    model.HitFlash.UpdateTo flash |> ignore
    model.AttackPulse.UpdateTo pulse |> ignore

    let damage = args.Dps * args.Dt
    applyDamage(damage, args.Stage, model)

  let applyManualStrike
    (clickDamage: float<Damage>, stage: StageDef, model: CombatModel)
    : CombatEvent list =
    model.AttackPulse.UpdateTo 1f |> ignore
    model.HitFlash.UpdateTo 0.65f |> ignore
    applyDamage(clickDamage, stage, model)

  let tryAdvanceStage(model: CombatModel) : CombatEvent list =
    let canBreak = AVal.getValue model.BarrierBroken
    let currentIdx = AVal.getValue model.StageIndex

    if not canBreak then
      []
    else
      match Catalog.nextStageIndex currentIdx with
      | ValueNone -> []
      | ValueSome nextIdx ->
        let nextStage = Catalog.stageAt nextIdx
        model.StageIndex.UpdateTo nextIdx |> ignore
        model.EnemyMaxHp.UpdateTo nextStage.BaseEnemyHp |> ignore
        model.EnemyHp.UpdateTo nextStage.BaseEnemyHp |> ignore
        model.KillsInStage.UpdateTo 0 |> ignore
        model.BarrierBroken.UpdateTo false |> ignore
        model.HitFlash.UpdateTo 0f |> ignore
        [ StageAdvanced nextIdx ]
