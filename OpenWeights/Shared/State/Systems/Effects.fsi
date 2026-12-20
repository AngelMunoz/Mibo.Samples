namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type ParticleBurstArgs = {
  Pos: Vector2
  Count: int
  Rgb: struct (byte * byte * byte)
  Speed: float32
  SizePx: float32
}

[<Struct>]
type FloatingTextSpawnArgs = {
  Pos: Vector2
  Text: string
  Rgb: struct (byte * byte * byte)
  StartHeightPx: float32
}

[<Sealed>]
type EffectsModel =
  new: unit -> EffectsModel
  member ParticlesSnapshot: cval<ParticleView[]>
  member TextsSnapshot: cval<FloatingTextView[]>

module Effects =
  val init: unit -> EffectsModel
  val clear: model: EffectsModel -> unit
  val spawnBurst: args: ParticleBurstArgs * model: EffectsModel -> unit
  val spawnText: args: FloatingTextSpawnArgs * model: EffectsModel -> unit
  val tick: dt: float32 * model: EffectsModel -> unit
