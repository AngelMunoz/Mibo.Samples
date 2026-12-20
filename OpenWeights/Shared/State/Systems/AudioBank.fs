namespace OpenWeights.State.Systems

open System.Collections.Generic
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
type AudioBank() =
  let mutable service: IAudio voption = ValueNone
  let lastPlayed = Dictionary<SoundCue, float32>()
  let lastKeyPlayed = Dictionary<string, float32>()
  member val Muted = CVal.create false
  member val PlayCount = CVal.create 0

  member _.Service
    with get () = service
    and set v = service <- v

  member _.LastPlayed = lastPlayed
  member _.LastKeyPlayed = lastKeyPlayed

module AudioBank =

  [<Literal>]
  let AmbientMusicKey = "ow_ambient"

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
    | SkillCastCue -> "ow_skill"

  let cooldownFor(cue: SoundCue) : float32 =
    match cue with
    | ShootVolley -> 0.08f
    | EnemyKilledCue -> 0.07f
    | ShardPickupCue -> 0.06f
    | UpgradeBoughtCue -> 0.05f
    | HazardActivatedCue -> 0.25f
    | SkillCastCue -> 0.15f
    | BossSpawnedCue
    | SoftRebootCue
    | StageClearedCue
    | PrestigeRsiCue -> 0.35f

  let init() : AudioBank = AudioBank()

  let attach(audio: IAudio, bank: AudioBank) : unit =
    bank.Service <- ValueSome audio
    audio.SetMusicVolume 0.80f
    audio.PlayMusic AmbientMusicKey
    let muted = AVal.getValue bank.Muted
    audio.SetMasterVolume(if muted then 0f else 1f)

  let heroShotVoice(lang: LanguageId) : Voice =
    match lang with
    | FSharp -> {
        Volume = 0.18f
        Pan = 0f
        Pitch = 1.00f
      }
    | CSharp -> {
        Volume = 0.18f
        Pan = 0f
        Pitch = 0.86f
      }
    | GSharp -> {
        Volume = 0.22f
        Pan = 0f
        Pitch = 1.28f
      }
    | Mew -> {
        Volume = 0.20f
        Pan = 0f
        Pitch = 1.50f
      }
    | Oly -> {
        Volume = 0.22f
        Pan = 0f
        Pitch = 0.72f
      }

  let playThrottled
    (
      key: string,
      cue: SoundCue,
      voice: Voice,
      cooldown: float32,
      elapsedSec: float32,
      bank: AudioBank
    ) : unit =
    let muted = AVal.getValue bank.Muted

    if not muted then
      let ready =
        match bank.LastKeyPlayed.TryGetValue key with
        | true, prev -> elapsedSec - prev >= cooldown
        | false, _ -> true

      if ready then
        bank.LastKeyPlayed[key] <- elapsedSec
        bank.PlayCount.Set(AVal.getValue bank.PlayCount + 1)

        match bank.Service with
        | ValueSome audio -> audio.Play(keyFor cue, voice)
        | ValueNone -> ()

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
