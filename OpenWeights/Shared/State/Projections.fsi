namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type UpgradeCardSnapshot = {
  Def: UpgradeDef
  Level: int<Level>
  NextCost: float<Tokens>
  Affordable: bool
  IsMaxed: bool
}

[<Sealed>]
type Projections =
  new: economy: EconomyModel * combat: CombatModel -> Projections
  member CurrentStage: aval<StageDef>
  member ActiveHeroes: aval<LanguageDef[]>
  member ClickPower: aval<float<Damage>>
  member TotalDps: aval<float<Damage / Seconds>>
  member EnemyHpRatio: aval<float32>
  member CanBreakthrough: aval<bool>
  member UpgradeCards: aval<UpgradeCardSnapshot[]>
