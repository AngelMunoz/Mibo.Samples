namespace OpenWeights.MonoGameHost

open Mibo.Elmish
open Mibo.Elmish.Graphics2D
open OpenWeights.State

module ArenaView =

  val view:
    ctx: GameContext ->
    frame: Frame.RenderFrame ->
    buffer: RenderBuffer2D ->
      unit
