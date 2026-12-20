namespace OpenWeights.State.Systems

open System
open Mibo.Adaptive
open OpenWeights.State

type EconomyModel() =
  member val Tokens = CVal.create 0.0<Tokens> with get, set
  member val TotalTokensEarned = CVal.create 0.0<Tokens> with get, set
  member val UpgradeLevels = CMap.empty<UpgradeId, int<Level>> with get, set
  member val UnlockedLanguages = CMap.empty<LanguageId, bool> with get, set

module Economy =

  let init(startingTokens: float<Tokens>) : EconomyModel =
    let model = EconomyModel()
    model.Tokens.Set startingTokens
    model.TotalTokensEarned.Set startingTokens
    model.UnlockedLanguages |> CMap.addOrUpdate FSharp true
    model

  let levelOf(upgradeId: UpgradeId, model: EconomyModel) : int<Level> =
    model.UpgradeLevels
    |> CMap.tryGetValue upgradeId
    |> ValueOption.defaultValue 0<Level>

  let costFor(def: UpgradeDef, currentLevel: int<Level>) : float<Tokens> =
    let raw = float def.BaseCost * (def.CostGrowth ** float(int currentLevel))
    Math.Ceiling raw * 1.0<Tokens>

  let earnTokens(amount: float<Tokens>, model: EconomyModel) : unit =
    if amount > 0.0<Tokens> then
      let current = AVal.getValue model.Tokens
      let total = AVal.getValue model.TotalTokensEarned
      model.Tokens.UpdateTo(current + amount) |> ignore
      model.TotalTokensEarned.UpdateTo(total + amount) |> ignore

  let tryPurchase
    (upgradeId: UpgradeId, model: EconomyModel)
    : Result<EconomyEvent list, PurchaseError> =
    match Catalog.tryFindUpgrade upgradeId with
    | ValueNone -> Error(UnknownUpgrade upgradeId)
    | ValueSome def ->
      let currentLevel = levelOf(upgradeId, model)

      if currentLevel >= def.MaxLevel then
        Error(MaxLevelReached upgradeId)
      else
        let cost = costFor(def, currentLevel)
        let available = AVal.getValue model.Tokens

        if available < cost then
          Error(InsufficientTokens(cost, available))
        else
          let nextLevel =
            LanguagePrimitives.Int32WithMeasure<Level>(int currentLevel + 1)

          model.Tokens.UpdateTo(available - cost) |> ignore
          model.UpgradeLevels |> CMap.addOrUpdate upgradeId nextLevel

          match def.Effect with
          | RecruitHero(hero, _) ->
            model.UnlockedLanguages |> CMap.addOrUpdate hero true
            Ok [ UpgradePurchased(upgradeId, nextLevel); HeroRecruited hero ]
          | _ -> Ok [ UpgradePurchased(upgradeId, nextLevel) ]
