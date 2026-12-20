namespace OpenWeights

open Mibo.Adaptive
open Mibo.Elmish
open OpenWeights.State

module Input =

  val subscriptions:
    cell: StateCell ->
    frameCtx: AdaptiveFrameContext ->
      amap<SubId, AdaptiveSub>
