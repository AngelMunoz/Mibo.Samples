namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Elmish
open OpenWeights.State
open OpenWeights.State.Systems

module Application =

  val ArenaViewportCenter: Vector2

  val internal handleStaminaEvents:
    state: State * events: StaminaEvent list -> unit

  val manualStrike: state: State -> unit

  val setMoveDirection: screenDir: Vector2 * state: State -> unit

  val moveToScreenPos: screenPos: Vector2 * state: State -> unit

  val toggleAutoMode: state: State -> unit

  val buyUpgrade:
    upgradeId: UpgradeId * state: State -> Result<unit, PurchaseError>

  val tryBuyUpgradeAtScreenPos: screenPos: Vector2 * state: State -> bool

  val setTrayTab: tab: TrayTab * state: State -> unit

  val buyHotkeyOnActiveTab: hotkey: int * state: State -> bool

  val setAutoPolicy: policy: AutoBuyPolicy * state: State -> unit

  val toggleAutoAdvance: state: State -> unit

  val castSkill: id: SkillId * state: State -> bool

  val breakthroughStage: state: State -> unit

  val requestStageAdvance: state: State -> unit

  val captureSaveData: state: State -> SaveData

  val applySaveData:
    data: SaveData * state: State -> Result<unit, StageLoadError>

  val saveGame: state: State -> Result<unit, SaveError>

  val loadGame: state: State -> Result<unit, LoadError>

  val resetProgress: state: State -> Result<unit, StageLoadError>

  val triggerPrestige: state: State -> Result<int, StageLoadError>

  val toggleMute: state: State -> unit

  val init:
    getState: (unit -> State) ->
    ctx: AdaptiveFrameContext ->
      AdaptiveInit<Frame.RenderFrame>

  val update:
    getState: (unit -> State) ->
    ctx: AdaptiveContext ->
    gameTime: GameTime ->
      unit

  val program:
    boot: (AdaptiveFrameContext -> unit) ->
    getState: (unit -> State) ->
    subscribe: (AdaptiveFrameContext -> amap<SubId, AdaptiveSub>) ->
      AdaptiveProgram<Frame.RenderFrame>
