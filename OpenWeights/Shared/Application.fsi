namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Elmish
open OpenWeights.State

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

  val breakthroughStage: state: State -> unit

  val init:
    getState: (unit -> State) ->
    _ctx: AdaptiveFrameContext ->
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
