namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open Mibo.Audio
open OpenWeights.State

[<Struct>]
type SoundCue =
  | ShootVolley
  | EnemyKilledCue
  | ShardPickupCue
  | UpgradeBoughtCue
  | BossSpawnedCue
  | HazardActivatedCue
  | SoftRebootCue
  | StageClearedCue
  | PrestigeRsiCue
  | SkillCastCue

[<Sealed>]
type AudioBank =
  new: unit -> AudioBank
  member Muted: cval<bool>
  member PlayCount: cval<int>
  member CurrentTrack: string with get, set

module AudioBank =
  [<Literal>]
  val AmbientMusicKey: string = "ow_ambient"

  [<Literal>]
  val MisantropicMusicKey: string = "ow_music_misantropic"

  [<Literal>]
  val ClosedAiMusicKey: string = "ow_music_closedai"

  [<Literal>]
  val BossMusicKey: string = "ow_music_boss"

  val keyFor: cue: SoundCue -> string
  val trackKeyFor: company: CompanyId * bossActive: bool -> string
  val init: unit -> AudioBank
  val attach: audio: IAudio * bank: AudioBank -> unit
  val toSpatial3D: pos: Vector2 -> Vector3
  val listenerAt: pos: Vector2 -> vel: Vector2 -> AudioListener3D
  val setTrack: trackKey: string * bank: AudioBank -> unit
  val toggleMute: bank: AudioBank -> bool
  val heroShotVoice: lang: LanguageId -> Voice
  val play: cue: SoundCue * elapsedSec: float32 * bank: AudioBank -> unit

  val playThrottled:
    key: string *
    cue: SoundCue *
    voice: Voice *
    cooldown: float32 *
    elapsedSec: float32 *
    bank: AudioBank ->
      unit

  val playAt:
    cue: SoundCue * worldPos: Vector2 * elapsedSec: float32 * bank: AudioBank ->
      unit

  val playThrottledAt:
    key: string *
    cue: SoundCue *
    voice: Voice *
    worldPos: Vector2 *
    cooldown: float32 *
    elapsedSec: float32 *
    bank: AudioBank ->
      unit
