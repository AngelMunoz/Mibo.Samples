namespace OpenWeights.State.Systems

open System.Collections.Generic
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
type AudioBank() =
  let mutable service: IAudio voption = ValueNone
  let mutable currentTrack = ""
  let lastPlayed = Dictionary<SoundCue, float32>()
  let lastKeyPlayed = Dictionary<string, float32>()
  member val Muted = CVal.create false
  member val PlayCount = CVal.create 0

  member _.Service
    with get () = service
    and set v = service <- v

  member _.CurrentTrack
    with get () = currentTrack
    and set v = currentTrack <- v

  member _.LastPlayed = lastPlayed
  member _.LastKeyPlayed = lastKeyPlayed

module AudioBank =

  [<Literal>]
  let AmbientMusicKey = "ow_ambient"

  [<Literal>]
  let MisantropicMusicKey = "ow_music_misantropic"

  [<Literal>]
  let ClosedAiMusicKey = "ow_music_closedai"

  [<Literal>]
  let BossMusicKey = "ow_music_boss"

  let trackKeyFor(company: CompanyId, bossActive: bool) : string =
    if bossActive then
      BossMusicKey
    else
      match company with
      | Misantropic -> MisantropicMusicKey
      | ClosedAI -> ClosedAiMusicKey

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

  let setTrack(trackKey: string, bank: AudioBank) : unit =
    if bank.CurrentTrack <> trackKey then
      bank.CurrentTrack <- trackKey

      match bank.Service with
      | ValueSome audio -> audio.PlayMusic trackKey
      | ValueNone -> ()

  let spatialConfig: SpatialConfig3D = {
    Mode = SpatialMode.Native
    Attenuation = SpatialAttenuation.InverseDistance
    MinDistance = 1.5f
    MaxDistance = 24.0f
    Rolloff = 1.0f
    DistanceScale = 1.0f
    DopplerScale = 1.0f
    SpeedOfSound = 343.0f
  }

  /// Maps 2:1 isometric world coordinates into right-handed 3D space so
  /// screen-right (x - y) aligns with +X and screen-down (x + y) with +Z.
  let toSpatial3D(pos: Vector2) : Vector3 =
    Vector3(pos.X - pos.Y, 0.0f, pos.X + pos.Y)

  let listenerAt (pos: Vector2) (vel: Vector2) : AudioListener3D = {
    Position = toSpatial3D pos
    Forward = -Vector3.UnitZ
    Up = Vector3.UnitY
    Velocity = toSpatial3D vel
  }

  let attach(audio: IAudio, bank: AudioBank) : unit =
    bank.Service <- ValueSome audio
    let muted = AVal.getValue bank.Muted
    audio.SetMasterVolume(if muted then 0f else 1f)
    audio.SetSpatialConfig spatialConfig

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

  let playAt
    (cue: SoundCue, worldPos: Vector2, elapsedSec: float32, bank: AudioBank)
    : unit =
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
        | ValueSome audio ->
          audio.Play3D(keyFor cue, AudioEmitter3D.at(toSpatial3D worldPos))
        | ValueNone -> ()

  let playThrottledAt
    (
      key: string,
      cue: SoundCue,
      voice: Voice,
      worldPos: Vector2,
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
        | ValueSome audio ->
          audio.Play3D(
            keyFor cue,
            AudioEmitter3D.at(toSpatial3D worldPos),
            voice
          )
        | ValueNone -> ()
