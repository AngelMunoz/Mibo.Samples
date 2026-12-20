namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type WorldConfig = {
  StartingTokens: float<Tokens>
  InitialStageIndex: int<StageIdx>
}

module WorldConfig =
  let defaults: WorldConfig = {
    StartingTokens = 0.0<Tokens>
    InitialStageIndex = 0<StageIdx>
  }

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
type StateCell(value: State) =
  member val Value = value with get, set

module State =

  let init(cfg: WorldConfig) : Result<State, StageLoadError> =
    let stage = Catalog.stageAt cfg.InitialStageIndex

    StageLayout.loadStage stage
    |> Result.map(fun layout ->
      let economy = Economy.init cfg.StartingTokens
      let swarms = Swarms.init stage
      let projectiles = Projectiles.init()
      let stamina = Stamina.init()
      let debuffs = Debuffs.init()
      let effects = Effects.init()
      let movement = PartyMovement.init layout
      let projections = Projections(economy, swarms, stamina)

      {
        Economy = economy
        Swarms = swarms
        Projectiles = projectiles
        Stamina = stamina
        Debuffs = debuffs
        Effects = effects
        Movement = movement
        Projections = projections
        Arena = CVal.create layout
        Elapsed = CVal.create 0f
        StatusBanner =
          CVal.create
            "Arrows/WASD/Click: Move (2.5s -> Auto) | TAB: Auto | SPACE: Volley | Click or 1-8: Upgrades | ENTER: Next"
      })
