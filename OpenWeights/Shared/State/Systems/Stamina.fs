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

type StaminaModel(?maxStamina: float<Stamina>) =
  let initial = defaultArg maxStamina 100.0<Stamina>
  member val Current = CVal.create initial
  member val DrainPerSec = CVal.create 0.0<Stamina / Seconds>
  member val RebootCount = CVal.create 0
  member val RebootFlash = CVal.create 0f

module Stamina =

  [<Literal>]
  let BaseMaxStamina = 100.0

  [<Literal>]
  let BaseRegenPerSec = 4.5

  let init() : StaminaModel =
    StaminaModel(maxStamina = BaseMaxStamina * 1.0<Stamina>)

  let tick(args: StaminaTickArgs, model: StaminaModel) : StaminaEvent list =
    let dtSec = float32(float args.Dt)
    let flash = max 0f (AVal.getValue model.RebootFlash - dtSec * 2.2f)
    model.RebootFlash.Set flash

    let effectiveDrain = args.RawDrainRate * max 0.15 args.DrainMultiplier
    model.DrainPerSec.Set effectiveDrain

    let regen =
      if effectiveDrain <= 0.01<Stamina / Seconds> then
        BaseRegenPerSec * 1.0<Stamina / Seconds>
      else
        0.0<Stamina / Seconds>

    let current = AVal.getValue model.Current
    let next = current + (regen - effectiveDrain) * args.Dt

    if next <= 0.0<Stamina> then
      model.Current.Set 0.0<Stamina>
      [ StaminaExhausted ]
    else
      let clamped = min args.MaxStamina next
      model.Current.Set clamped
      []

  let softReboot(maxStamina: float<Stamina>, model: StaminaModel) : int =
    let reboots = AVal.getValue model.RebootCount + 1
    model.RebootCount.Set reboots
    model.Current.Set maxStamina
    model.DrainPerSec.Set 0.0<Stamina / Seconds>
    model.RebootFlash.Set 1f
    reboots

  let restoreFull(maxStamina: float<Stamina>, model: StaminaModel) : unit =
    model.Current.Set maxStamina
    model.DrainPerSec.Set 0.0<Stamina / Seconds>

  let restoreRebootCount(count: int, model: StaminaModel) : unit =
    model.RebootCount.Set(max 0 count)
