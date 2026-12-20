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

type StaminaModel() =
  member val Current = CVal.create 100.0<Stamina> with get, set
  member val DrainPerSec = CVal.create 0.0<Stamina / Seconds> with get, set
  member val RebootCount = CVal.create 0 with get, set
  member val RebootFlash = CVal.create 0f with get, set

module Stamina =

  [<Literal>]
  let BaseMaxStamina = 100.0

  [<Literal>]
  let BaseRegenPerSec = 4.5

  let init() : StaminaModel =
    let model = StaminaModel()
    model.Current.Set(BaseMaxStamina * 1.0<Stamina>)
    model

  let tick(args: StaminaTickArgs, model: StaminaModel) : StaminaEvent list =
    let dtSec = float32(float args.Dt)
    let flash = max 0f (AVal.getValue model.RebootFlash - dtSec * 2.2f)
    model.RebootFlash.UpdateTo flash |> ignore

    let effectiveDrain = args.RawDrainRate * max 0.15 args.DrainMultiplier
    model.DrainPerSec.UpdateTo effectiveDrain |> ignore

    let regen =
      if effectiveDrain <= 0.01<Stamina / Seconds> then
        BaseRegenPerSec * 1.0<Stamina / Seconds>
      else
        0.0<Stamina / Seconds>

    let current = AVal.getValue model.Current
    let next = current + (regen - effectiveDrain) * args.Dt

    if next <= 0.0<Stamina> then
      model.Current.UpdateTo 0.0<Stamina> |> ignore
      [ StaminaExhausted ]
    else
      let clamped = min args.MaxStamina next
      model.Current.UpdateTo clamped |> ignore
      []

  let softReboot(maxStamina: float<Stamina>, model: StaminaModel) : int =
    let reboots = AVal.getValue model.RebootCount + 1
    model.RebootCount.Set reboots
    // Use Set instead of UpdateTo: if Current was written to 0 earlier in the
    // same Transaction, UpdateTo compares against the pre-tx committed value.
    model.Current.Set maxStamina
    model.DrainPerSec.Set 0.0<Stamina / Seconds>
    model.RebootFlash.Set 1f
    reboots

  let restoreFull(maxStamina: float<Stamina>, model: StaminaModel) : unit =
    model.Current.Set maxStamina
    model.DrainPerSec.Set 0.0<Stamina / Seconds>

  let restoreRebootCount(count: int, model: StaminaModel) : unit =
    model.RebootCount.Set(max 0 count)
