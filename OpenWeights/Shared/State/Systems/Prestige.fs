namespace OpenWeights.State.Systems

open System
open Mibo.Adaptive
open OpenWeights.State

[<Sealed>]
type PrestigeModel() =
  member val OpenRsiCount = CVal.create 0 with get, set
  member val OpenWeightShards = CVal.create 0 with get, set

module Prestige =

  [<Literal>]
  let FinalStageIndex = 6

  [<Literal>]
  let DpsBonusPerShard = 0.50

  [<Literal>]
  let StaminaBonusPerShard = 0.10

  let init() : PrestigeModel = PrestigeModel()

  let canPrestige(stageIdx: int<StageIdx>, stageCleared: bool) : bool =
    stageCleared && int stageIdx >= FinalStageIndex

  let computeShardGain(totalTokensEarned: float<Tokens>) : int =
    let raw = Math.Floor(Math.Sqrt(max 0.0 (float totalTokensEarned / 1000.0)))
    max 1 (int raw)

  let dpsMultiplierFor(shards: int) : float =
    1.0 + float(max 0 shards) * DpsBonusPerShard

  let staminaBonusFor(shards: int) : float<Stamina> =
    float(max 0 shards) * 100.0 * StaminaBonusPerShard * 1.0<Stamina>

  let triggerOpenRsi
    (totalTokensEarned: float<Tokens>, model: PrestigeModel)
    : int =
    let gained = computeShardGain totalTokensEarned
    let nextCount = AVal.getValue model.OpenRsiCount + 1
    let nextShards = AVal.getValue model.OpenWeightShards + gained
    model.OpenRsiCount.Set nextCount
    model.OpenWeightShards.Set nextShards
    gained

  let restore
    (openRsiCount: int, openWeightShards: int, model: PrestigeModel)
    : unit =
    model.OpenRsiCount.Set(max 0 openRsiCount)
    model.OpenWeightShards.Set(max 0 openWeightShards)
