namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type UpgradeCardSnapshot = {
  Def: UpgradeDef
  Level: int<Level>
  NextCost: float<Tokens>
  Affordable: bool
  IsMaxed: bool
  IsLocked: bool
}

[<Sealed>]
type Projections =
  new:
    economy: EconomyModel *
    swarms: SwarmsModel *
    stamina: StaminaModel *
    prestige: PrestigeModel ->
      Projections

  member CurrentStage: aval<StageDef>
  member ActiveHeroes: aval<LanguageDef[]>
  member ClickPower: aval<float<Damage>>
  member TotalDps: aval<float<Damage / Seconds>>
  member TokenMultiplier: aval<float>
  member MaxStamina: aval<float<Stamina>>
  member StaminaDrainMultiplier: aval<float>
  member StaminaRatio: aval<float32>
  member BossHpRatio: aval<float32>
  member CanBreakthrough: aval<bool>
  member CanPrestige: aval<bool>
  member PendingShards: aval<int>
  member OpenRsiCount: aval<int>
  member OpenWeightShards: aval<int>
  member UpgradeCards: aval<UpgradeCardSnapshot[]>
  member GlobalCards: aval<UpgradeCardSnapshot[]>
  member SquadCards: aval<UpgradeCardSnapshot[]>
