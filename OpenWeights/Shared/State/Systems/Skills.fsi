namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type SkillId =
  | PipelineOverdrive
  | GcCollect
  | RoslynStorm
  | ReactiveCascade
  | CrescentBarrage
  | DirectIlLance

[<Struct>]
type SkillSlotView = {
  Id: SkillId
  HotkeyLabel: string
  Name: string
  CooldownLeft: float32
  MaxCooldown: float32
  Unlocked: bool
  Ready: bool
}

[<Struct>]
type SkillWaveView = {
  Pos: Vector2
  MaxRadius: float32
  Progress: float32
  Rgb: struct (byte * byte * byte)
}

[<Struct>]
type SkillEffect =
  | BurstAreaDamage of
    origin: Vector2 *
    radius: float32 *
    dpsMultiplier: float *
    rgb: struct (byte * byte * byte) *
    banner: string
  | PurgeHazardsAndHeal of staminaFraction: float * origin: Vector2

[<Sealed>]
type SkillsModel =
  new: unit -> SkillsModel
  member SlotsSnapshot: cval<SkillSlotView[]>
  member WavesSnapshot: cval<SkillWaveView[]>

module Skills =
  val labelOf: id: SkillId -> string
  val cooldownOf: id: SkillId -> float32
  val requiredHero: id: SkillId -> LanguageId voption
  val init: unit -> SkillsModel
  val clear: model: SkillsModel -> unit

  val tryCast:
    id: SkillId *
    origin: Vector2 *
    activeHeroes: LanguageDef[] *
    model: SkillsModel ->
      SkillEffect voption

  val tick:
    dt: float32 * activeHeroes: LanguageDef[] * model: SkillsModel -> unit
