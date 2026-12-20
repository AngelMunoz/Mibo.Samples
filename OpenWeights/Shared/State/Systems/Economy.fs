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

  [<Struct>]
  type PurchaseCtx = {
    Model: EconomyModel
    Def: UpgradeDef
    CurrentLevel: int<Level>
    Cost: float<Tokens>
    Available: float<Tokens>
  }

  let inline checkHeroUnlocked
    (ctx: PurchaseCtx)
    : Result<PurchaseCtx, PurchaseError> =
    match ctx.Def.Scope with
    | GlobalUpgrade -> Ok ctx
    | LanguageUpgrade owner ->
      match CMap.tryGetValue owner ctx.Model.UnlockedLanguages with
      | ValueSome true -> Ok ctx
      | _ -> Error(HeroLocked owner)

  let inline checkBelowMax
    (ctx: PurchaseCtx)
    : Result<PurchaseCtx, PurchaseError> =
    if ctx.CurrentLevel >= ctx.Def.MaxLevel then
      Error(MaxLevelReached ctx.Def.Id)
    else
      Ok ctx

  let inline checkAffordable
    (ctx: PurchaseCtx)
    : Result<PurchaseCtx, PurchaseError> =
    if ctx.Available < ctx.Cost then
      Error(InsufficientTokens(ctx.Cost, ctx.Available))
    else
      Ok ctx

  let inline applyPurchase(ctx: PurchaseCtx) : EconomyEvent list =
    let nextLevel =
      LanguagePrimitives.Int32WithMeasure<Level>(int ctx.CurrentLevel + 1)

    ctx.Model.Tokens.Set(ctx.Available - ctx.Cost)
    ctx.Model.UpgradeLevels |> CMap.addOrUpdate ctx.Def.Id nextLevel

    match ctx.Def.Effect with
    | RecruitHero(hero, _) ->
      ctx.Model.UnlockedLanguages |> CMap.addOrUpdate hero true
      [ UpgradePurchased(ctx.Def.Id, nextLevel); HeroRecruited hero ]
    | _ -> [ UpgradePurchased(ctx.Def.Id, nextLevel) ]

  let tryPurchase
    (upgradeId: UpgradeId, model: EconomyModel)
    : Result<EconomyEvent list, PurchaseError> =
    Catalog.tryFindUpgrade upgradeId
    |> ValueOption.map(fun def ->
      let currentLevel = levelOf(upgradeId, model)

      Ok {
        Model = model
        Def = def
        CurrentLevel = currentLevel
        Cost = costFor(def, currentLevel)
        Available = AVal.getValue model.Tokens
      })
    |> ValueOption.defaultValue(Error(UnknownUpgrade upgradeId))
    |> Result.bind checkHeroUnlocked
    |> Result.bind checkBelowMax
    |> Result.bind checkAffordable
    |> Result.map applyPurchase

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
