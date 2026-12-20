namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type StaminaTickArgs = {
  Dt: float<Seconds>
  MaxStamina: float<Stamina>
  RawDrainRate: float<Stamina / Seconds>
  DrainMultiplier: float
}

type StaminaModel =
  new: ?maxStamina: float<Stamina> -> StaminaModel
  member Current: cval<float<Stamina>>
  member DrainPerSec: cval<float<Stamina / Seconds>>
  member RebootCount: cval<int>
  member RebootFlash: cval<float32>

module Stamina =

  [<Literal>]
  val BaseMaxStamina: float = 100.0

  [<Literal>]
  val BaseRegenPerSec: float = 4.5

  val init: unit -> StaminaModel

  val tick: args: StaminaTickArgs * model: StaminaModel -> StaminaEvent list

  val softReboot: maxStamina: float<Stamina> * model: StaminaModel -> int

  val restoreFull: maxStamina: float<Stamina> * model: StaminaModel -> unit

  val restoreRebootCount: count: int * model: StaminaModel -> unit
