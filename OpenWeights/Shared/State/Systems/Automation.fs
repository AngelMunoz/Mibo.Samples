namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

[<Sealed>]
type AutomationModel() =
  let mutable cooldown = 0.45f
  let mutable seed = 17
  member val Policy = CVal.create AutoBuyPolicy.ManualOnly
  member val AutoAdvance = CVal.create false
  member val ActiveTab = CVal.create TrayTab.GlobalTab

  member _.Cooldown
    with get () = cooldown
    and set v = cooldown <- v

  member _.Seed
    with get () = seed
    and set v = seed <- v

module Automation =

  let allPolicies: AutoBuyPolicy[] = [|
    ManualOnly
    RecruitFirst
    GlobalFirst
    CheapestFirst
    FocusLanguage FSharp
    SurvivalFirst
    RandomAffordable
  |]

  let policyLabel(policy: AutoBuyPolicy) : string =
    match policy with
    | ManualOnly -> "OFF (Manual)"
    | RecruitFirst -> "Recruit First"
    | GlobalFirst -> "Global First"
    | CheapestFirst -> "Cheapest"
    | FocusLanguage FSharp -> "Focus F#"
    | FocusLanguage lang -> $"Focus %A{lang}"
    | SurvivalFirst -> "Survival (Stam)"
    | RandomAffordable -> "Random"

  let init() : AutomationModel = AutomationModel()

  let setPolicy(policy: AutoBuyPolicy, model: AutomationModel) : unit =
    model.Policy.Set policy

  let toggleAutoAdvance(model: AutomationModel) : bool =
    let next = not(AVal.getValue model.AutoAdvance)
    model.AutoAdvance.Set next
    next

  let setTab(tab: TrayTab, model: AutomationModel) : unit =
    model.ActiveTab.Set tab

  let isRecruit(def: UpgradeDef) : bool =
    match def.Effect with
    | RecruitHero _ -> true
    | _ -> false

  let isSurvival(def: UpgradeDef) : bool =
    match def.Effect with
    | StaminaEfficiency _ -> true
    | _ -> false

  let cheapestOf
    (items: (UpgradeDef * float<Tokens> * bool * bool)[])
    : UpgradeId voption =
    let mutable bestCost = System.Double.MaxValue
    let mutable bestId: UpgradeId voption = ValueNone

    for def, cost, affordable, locked in items do
      if affordable && not locked && float cost < bestCost then
        bestCost <- float cost
        bestId <- ValueSome def.Id

    bestId

  /// Selects the next upgrade according to policy from
  /// `(def, nextCost, affordable, isLocked)` tuples.
  let chooseNextUpgrade
    (
      policy: AutoBuyPolicy,
      candidates: (UpgradeDef * float<Tokens> * bool * bool)[],
      staminaRatio: float32,
      seed: int
    ) : UpgradeId voption =
    let buyable =
      candidates
      |> Array.filter(fun (_, _, affordable, locked) ->
        affordable && not locked)

    if buyable.Length = 0 then
      ValueNone
    else
      match policy with
      | ManualOnly -> ValueNone
      | CheapestFirst -> cheapestOf buyable
      | RecruitFirst ->
        let recruits = buyable |> Array.filter(fun (d, _, _, _) -> isRecruit d)

        if recruits.Length > 0 then
          cheapestOf recruits
        else
          cheapestOf buyable
      | GlobalFirst ->
        let globals =
          buyable |> Array.filter(fun (d, _, _, _) -> d.Scope = GlobalUpgrade)

        if globals.Length > 0 then
          cheapestOf globals
        else
          cheapestOf buyable
      | FocusLanguage lang ->
        let focused =
          buyable
          |> Array.filter(fun (d, _, _, _) ->
            match d.Scope with
            | LanguageUpgrade owner -> owner = lang
            | GlobalUpgrade -> false)

        if focused.Length > 0 then
          cheapestOf focused
        else
          cheapestOf buyable
      | SurvivalFirst ->
        let surv = buyable |> Array.filter(fun (d, _, _, _) -> isSurvival d)

        if staminaRatio < 0.70f && surv.Length > 0 then
          cheapestOf surv
        else
          cheapestOf buyable
      | RandomAffordable ->
        let idx = abs seed % buyable.Length
        let def, _, _, _ = buyable[idx]
        ValueSome def.Id

  let tick
    (
      dt: float32,
      candidates: (UpgradeDef * float<Tokens> * bool * bool)[],
      staminaRatio: float32,
      model: AutomationModel
    ) : UpgradeId voption =
    let policy = AVal.getValue model.Policy

    if policy = ManualOnly then
      ValueNone
    else
      model.Cooldown <- model.Cooldown - max 0f dt

      if model.Cooldown > 0f then
        ValueNone
      else
        model.Cooldown <- 0.45f
        model.Seed <- (model.Seed * 1664525 + 1013904223) &&& 0x7FFFFFFF
        chooseNextUpgrade(policy, candidates, staminaRatio, model.Seed)
