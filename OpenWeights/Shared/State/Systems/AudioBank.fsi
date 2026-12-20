namespace OpenWeights.State.Systems

open Mibo.Adaptive
open Mibo.Audio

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

[<Sealed>]
type AudioBank =
  new: unit -> AudioBank
  member Muted: cval<bool>
  member PlayCount: cval<int>

module AudioBank =
  val keyFor: cue: SoundCue -> string
  val init: unit -> AudioBank
  val attach: audio: IAudio * bank: AudioBank -> unit
  val toggleMute: bank: AudioBank -> bool
  val play: cue: SoundCue * elapsedSec: float32 * bank: AudioBank -> unit
