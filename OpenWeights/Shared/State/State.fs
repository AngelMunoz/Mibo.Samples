namespace OpenWeights.State

open Mibo.Adaptive
open OpenWeights.State.Systems

type WorldConfig = {
  StartingTokens: float<Tokens>
  InitialStageIndex: int<StageIdx>
  SavePath: string
}

module WorldConfig =
  let defaults: WorldConfig = {
    StartingTokens = 0.0<Tokens>
    InitialStageIndex = 0<StageIdx>
    SavePath = Persistence.defaultSavePath()
  }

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
      let prestige = Prestige.init()
      let audio = AudioBank.init()
      let automation = Automation.init()
      let skills = Skills.init()
      let movement = PartyMovement.init layout
      let projections = Projections(economy, swarms, stamina, prestige)

      {
        Economy = economy
        Swarms = swarms
        Projectiles = projectiles
        Stamina = stamina
        Debuffs = debuffs
        Effects = effects
        Prestige = prestige
        Audio = audio
        Automation = automation
        Skills = skills
        Movement = movement
        Projections = projections
        Arena = CVal.create layout
        Elapsed = CVal.create 0f
        TransitionAlpha = CVal.create 0f
        TransitionPhase = CVal.create 0
        StatusBanner =
          CVal.create
            "Arrows/Click: Move | F1-F3: Tabs | 1-8: Buy | Q/E/R/F/X/C: Skills | SPACE: Volley | F5/F9: Save/Load"
        SavePath = cfg.SavePath
      })
