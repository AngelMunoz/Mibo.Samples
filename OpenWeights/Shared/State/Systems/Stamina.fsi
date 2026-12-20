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
  new: unit -> StaminaModel
  member Current: cval<float<Stamina>> with get, set
  member DrainPerSec: cval<float<Stamina / Seconds>> with get, set
  member RebootCount: cval<int> with get, set
  member RebootFlash: cval<float32> with get, set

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
