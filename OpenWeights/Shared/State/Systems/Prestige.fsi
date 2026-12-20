namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Sealed>]
type PrestigeModel =
  new: unit -> PrestigeModel
  member OpenRsiCount: cval<int>
  member OpenWeightShards: cval<int>

module Prestige =

  [<Literal>]
  val FinalStageIndex: int = 6

  [<Literal>]
  val DpsBonusPerShard: float = 0.50

  [<Literal>]
  val StaminaBonusPerShard: float = 0.10

  val init: unit -> PrestigeModel

  val canPrestige: stageIdx: int<StageIdx> * stageCleared: bool -> bool

  val computeShardGain: totalTokensEarned: float<Tokens> -> int

  val dpsMultiplierFor: shards: int -> float

  val staminaBonusFor: shards: int -> float<Stamina>

  val triggerOpenRsi:
    totalTokensEarned: float<Tokens> * model: PrestigeModel -> int

  val restore:
    openRsiCount: int * openWeightShards: int * model: PrestigeModel -> unit
