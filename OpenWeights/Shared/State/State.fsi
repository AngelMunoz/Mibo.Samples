namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type WorldConfig = {
  StartingTokens: float<Tokens>
  InitialStageIndex: int<StageIdx>
  SavePath: string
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
  Prestige: PrestigeModel
  Audio: AudioBank
  Automation: AutomationModel
  Skills: SkillsModel
  Movement: PartyMovementModel
  Projections: Projections
  Arena: cval<ArenaLayout>
  Elapsed: cval<float32>
  TransitionAlpha: cval<float32>
  TransitionPhase: cval<int>
  StatusBanner: cval<string>
  SavePath: string
}

[<Sealed>]
type StateCell =
  new: value: State -> StateCell
  member Value: State with get, set

module State =

  val init: cfg: WorldConfig -> Result<State, StageLoadError>
