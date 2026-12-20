namespace OpenWeights.RaylibHost

open Mibo.Elmish
open Mibo.Elmish.Graphics2D
open OpenWeights.State

module ArenaView =

  val view:
    _ctx: GameContext ->
    frame: Frame.RenderFrame ->
    buffer: RenderBuffer2D ->
      unit
