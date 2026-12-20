namespace OpenWeights.State.Systems

open System
open Mibo.Adaptive
open OpenWeights.State

type EconomyModel(?startingTokens: float<Tokens>) =
  let initial = defaultArg startingTokens 0.0<Tokens>
  let unlocked = CMap.empty<LanguageId, bool>

  do unlocked |> CMap.addOrUpdate FSharp true

  member val Tokens = CVal.create initial
  member val TotalTokensEarned = CVal.create initial
  member val UpgradeLevels = CMap.empty<UpgradeId, int<Level>>
  member val UnlockedLanguages = unlocked

module Economy =

  let init(startingTokens: float<Tokens>) : EconomyModel =
    EconomyModel(startingTokens = startingTokens)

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
      model.Tokens.Set(current + amount)
      model.TotalTokensEarned.Set(total + amount)

  let tryPurchase
    (upgradeId: UpgradeId, model: EconomyModel)
    : Result<EconomyEvent list, PurchaseError> =
    match Catalog.tryFindUpgrade upgradeId with
    | ValueNone -> Error(UnknownUpgrade upgradeId)
    | ValueSome def ->
      let heroLocked =
        match def.Scope with
        | GlobalUpgrade -> ValueNone
        | LanguageUpgrade owner ->
          match CMap.tryGetValue owner model.UnlockedLanguages with
          | ValueSome true -> ValueNone
          | _ -> ValueSome owner

      match heroLocked with
      | ValueSome reqHero -> Error(HeroLocked reqHero)
      | ValueNone ->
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

            model.Tokens.Set(available - cost)
            model.UpgradeLevels |> CMap.addOrUpdate upgradeId nextLevel

            match def.Effect with
            | RecruitHero(hero, _) ->
              model.UnlockedLanguages |> CMap.addOrUpdate hero true
              Ok [ UpgradePurchased(upgradeId, nextLevel); HeroRecruited hero ]
            | _ -> Ok [ UpgradePurchased(upgradeId, nextLevel) ]

  let resetForPrestige(model: EconomyModel) : unit =
    model.Tokens.Set 0.0<Tokens>

    for def in Catalog.upgrades do
      model.UpgradeLevels |> CMap.remove def.Id

    for lang in Catalog.languages do
      if lang.Id = FSharp then
        model.UnlockedLanguages |> CMap.addOrUpdate FSharp true
      else
        model.UnlockedLanguages |> CMap.remove lang.Id

  let restore
    (
      tokens: float<Tokens>,
      totalTokensEarned: float<Tokens>,
      upgrades: (UpgradeId * int<Level>)[],
      languages: LanguageId[],
      model: EconomyModel
    ) : unit =
    model.Tokens.Set(max 0.0<Tokens> tokens)
    model.TotalTokensEarned.Set(max 0.0<Tokens> totalTokensEarned)

    for def in Catalog.upgrades do
      model.UpgradeLevels |> CMap.remove def.Id

    for id, lvl in upgrades do
      if int lvl > 0 then
        model.UpgradeLevels |> CMap.addOrUpdate id lvl

    for lang in Catalog.languages do
      model.UnlockedLanguages |> CMap.remove lang.Id

    model.UnlockedLanguages |> CMap.addOrUpdate FSharp true

    for langId in languages do
      model.UnlockedLanguages |> CMap.addOrUpdate langId true

  let snapshotUpgrades(model: EconomyModel) : (UpgradeId * int<Level>)[] =
    let list = ResizeArray<UpgradeId * int<Level>>()

    for def in Catalog.upgrades do
      let lvl = levelOf(def.Id, model)

      if int lvl > 0 then
        list.Add(def.Id, lvl)

    list.ToArray()

  let snapshotLanguages(model: EconomyModel) : LanguageId[] =
    let list = ResizeArray<LanguageId>()

    for lang in Catalog.languages do
      match CMap.tryGetValue lang.Id model.UnlockedLanguages with
      | ValueSome true -> list.Add lang.Id
      | _ -> ()

    if not(list.Contains FSharp) then
      list.Insert(0, FSharp)

    list.ToArray()
