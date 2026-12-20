namespace OpenWeights.State.Systems

open Mibo.Adaptive
open OpenWeights.State

type EconomyModel =
  new: ?startingTokens: float<Tokens> -> EconomyModel
  member Tokens: cval<float<Tokens>>
  member TotalTokensEarned: cval<float<Tokens>>
  member UpgradeLevels: cmap<UpgradeId, int<Level>>
  member UnlockedLanguages: cmap<LanguageId, bool>

module Economy =

  val init: startingTokens: float<Tokens> -> EconomyModel

  val levelOf: upgradeId: UpgradeId * model: EconomyModel -> int<Level>

  val costFor: def: UpgradeDef * currentLevel: int<Level> -> float<Tokens>

  val earnTokens: amount: float<Tokens> * model: EconomyModel -> unit

  val tryPurchase:
    upgradeId: UpgradeId * model: EconomyModel ->
      Result<EconomyEvent list, PurchaseError>

  val resetForPrestige: model: EconomyModel -> unit

  val restore:
    tokens: float<Tokens> *
    totalTokensEarned: float<Tokens> *
    upgrades: (UpgradeId * int<Level>)[] *
    languages: LanguageId[] *
    model: EconomyModel ->
      unit

  val snapshotUpgrades: model: EconomyModel -> (UpgradeId * int<Level>)[]

  val snapshotLanguages: model: EconomyModel -> LanguageId[]
