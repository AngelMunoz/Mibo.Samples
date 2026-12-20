namespace OpenWeights.State.Systems

open System.Collections.Generic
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
type AudioBank() =
  let mutable service: IAudio voption = ValueNone
  let lastPlayed = Dictionary<SoundCue, float32>()
  member val Muted = CVal.create false with get, set
  member val PlayCount = CVal.create 0 with get, set

  member _.Service
    with get () = service
    and set v = service <- v

  member _.LastPlayed = lastPlayed

module AudioBank =

  let keyFor(cue: SoundCue) : string =
    match cue with
    | ShootVolley -> "ow_shoot"
    | EnemyKilledCue -> "ow_kill"
    | ShardPickupCue -> "ow_shard"
    | UpgradeBoughtCue -> "ow_upgrade"
    | BossSpawnedCue -> "ow_boss"
    | HazardActivatedCue -> "ow_hazard"
    | SoftRebootCue -> "ow_reboot"
    | StageClearedCue -> "ow_clear"
    | PrestigeRsiCue -> "ow_prestige"

  let cooldownFor(cue: SoundCue) : float32 =
    match cue with
    | ShootVolley -> 0.08f
    | EnemyKilledCue -> 0.07f
    | ShardPickupCue -> 0.06f
    | UpgradeBoughtCue -> 0.05f
    | HazardActivatedCue -> 0.25f
    | BossSpawnedCue
    | SoftRebootCue
    | StageClearedCue
    | PrestigeRsiCue -> 0.35f

  let init() : AudioBank = AudioBank()

  let attach(audio: IAudio, bank: AudioBank) : unit =
    bank.Service <- ValueSome audio

  let toggleMute(bank: AudioBank) : bool =
    let next = not(AVal.getValue bank.Muted)
    bank.Muted.Set next

    match bank.Service with
    | ValueSome audio -> audio.SetMasterVolume(if next then 0f else 1f)
    | ValueNone -> ()

    next

  let play(cue: SoundCue, elapsedSec: float32, bank: AudioBank) : unit =
    let muted = AVal.getValue bank.Muted

    if not muted then
      let cd = cooldownFor cue

      let ready =
        match bank.LastPlayed.TryGetValue cue with
        | true, prev -> elapsedSec - prev >= cd
        | false, _ -> true

      if ready then
        bank.LastPlayed[cue] <- elapsedSec
        bank.PlayCount.Set(AVal.getValue bank.PlayCount + 1)

        match bank.Service with
        | ValueSome audio -> audio.Play(keyFor cue)
        | ValueNone -> ()
