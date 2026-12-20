namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Sealed>]
type AutomationModel =
  new: unit -> AutomationModel
  member Policy: cval<AutoBuyPolicy>
  member AutoAdvance: cval<bool>
  member ActiveTab: cval<TrayTab>

module Automation =
  val allPolicies: AutoBuyPolicy[]
  val policyLabel: policy: AutoBuyPolicy -> string
  val init: unit -> AutomationModel
  val setPolicy: policy: AutoBuyPolicy * model: AutomationModel -> unit
  val toggleAutoAdvance: model: AutomationModel -> bool
  val setTab: tab: TrayTab * model: AutomationModel -> unit

  val chooseNextUpgrade:
    policy: AutoBuyPolicy *
    candidates: (UpgradeDef * float<Tokens> * bool * bool)[] *
    staminaRatio: float32 *
    seed: int ->
      UpgradeId voption

  val tick:
    dt: float32 *
    candidates: (UpgradeDef * float<Tokens> * bool * bool)[] *
    staminaRatio: float32 *
    model: AutomationModel ->
      UpgradeId voption
