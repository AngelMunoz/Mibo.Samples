namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type WorldConfig = {
  StartingTokens: float<Tokens>
  InitialStageIndex: int<StageIdx>
}

module WorldConfig =

  val defaults: WorldConfig

type State = {
  Economy: EconomyModel
  Swarms: SwarmsModel
  Projectiles: ProjectilesModel
  Stamina: StaminaModel
  Debuffs: DebuffsModel
  Effects: EffectsModel
  Movement: PartyMovementModel
  Projections: Projections
  Arena: cval<ArenaLayout>
  Elapsed: cval<float32>
  StatusBanner: cval<string>
}

[<Sealed>]
type StateCell =
  new: value: State -> StateCell
  member Value: State with get, set

module State =

  val init: cfg: WorldConfig -> Result<State, StageLoadError>
