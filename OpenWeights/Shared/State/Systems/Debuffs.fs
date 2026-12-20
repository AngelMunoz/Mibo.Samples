namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type DebuffTickArgs = {
  Dt: float32
  PartyPos: Vector2
  ArenaSize: Vector2
  Stage: StageDef
  BossAlive: bool
}

[<Struct>]
type HazardSlot = {
  mutable Active: bool
  mutable Kind: DebuffKind
  mutable Pos: Vector2
  mutable Radius: float32
  mutable Age: float32
  mutable TelegraphSec: float32
  mutable ActiveSec: float32
  mutable DrainRate: float<Stamina / Seconds>
  mutable SlowFactor: float32
  mutable ActivatedEmitted: bool
}

[<Sealed>]
type DebuffsModel() =
  let slots = Array.zeroCreate<HazardSlot> 8
  let mutable castCooldown = 1.6f
  let mutable castToggle = 0

  member val DrainPerSec = CVal.create 0.0<Stamina / Seconds> with get, set
  member val MoveSpeedMultiplier = CVal.create 1.0f with get, set

  member val ActiveDebuffName =
    CVal.create<string voption> ValueNone with get, set

  member val HazardsSnapshot = CVal.create<HazardZoneView[]> [||] with get, set
  member _.Slots = slots

  member _.CastCooldown
    with get () = castCooldown
    and set v = castCooldown <- v

  member _.CastToggle
    with get () = castToggle
    and set v = castToggle <- v

module Debuffs =

  let labelOf(kind: DebuffKind) : string =
    match kind with
    | FreeTierCap -> "FREE-TIER CAP"
    | EndlessThinkingLoop -> "THINKING LOOP"
    | WeeklyQuotaDepleted -> "QUOTA DEPLETED"
    | PoliteRefusalZone -> "POLITE REFUSAL"
    | ContextCompaction -> "CONTEXT COMPACTION"
    | MaxEffortOverclock -> "MAX EFFORT"
    | MoralLectureAura -> "MORAL LECTURE"
    | RegulatoryCaptureField -> "REGULATORY CAPTURE"

  let rgbOf(kind: DebuffKind) : struct (byte * byte * byte) =
    match kind with
    | FreeTierCap -> struct (240uy, 98uy, 128uy)
    | EndlessThinkingLoop -> struct (76uy, 210uy, 240uy)
    | WeeklyQuotaDepleted -> struct (245uy, 68uy, 76uy)
    | PoliteRefusalZone -> struct (240uy, 200uy, 138uy)
    | ContextCompaction -> struct (235uy, 152uy, 72uy)
    | MaxEffortOverclock -> struct (255uy, 118uy, 52uy)
    | MoralLectureAura -> struct (250uy, 208uy, 84uy)
    | RegulatoryCaptureField -> struct (218uy, 62uy, 92uy)

  [<Struct>]
  type DebuffSpec = {
    Kind: DebuffKind
    Radius: float32
    TelegraphSec: float32
    ActiveSec: float32
    DrainRate: float<Stamina / Seconds>
    SlowFactor: float32
    CooldownSec: float32
  }

  let specForStage(stage: StageDef, castToggle: int) : DebuffSpec =
    match int stage.Index with
    | 0 -> {
        Kind = FreeTierCap
        Radius = 1.9f
        TelegraphSec = 1.15f
        ActiveSec = 2.6f
        DrainRate = 10.0<Stamina / Seconds>
        SlowFactor = 1.0f
        CooldownSec = 3.8f
      }
    | 1 -> {
        Kind = EndlessThinkingLoop
        Radius = 2.1f
        TelegraphSec = 1.1f
        ActiveSec = 2.8f
        DrainRate = 13.0<Stamina / Seconds>
        SlowFactor = 0.72f
        CooldownSec = 3.4f
      }
    | 2 -> {
        Kind = WeeklyQuotaDepleted
        Radius = 2.3f
        TelegraphSec = 1.05f
        ActiveSec = 3.0f
        DrainRate = 17.0<Stamina / Seconds>
        SlowFactor = 0.85f
        CooldownSec = 3.2f
      }
    | 3 -> {
        Kind = PoliteRefusalZone
        Radius = 2.0f
        TelegraphSec = 1.0f
        ActiveSec = 2.7f
        DrainRate = 15.0<Stamina / Seconds>
        SlowFactor = 0.78f
        CooldownSec = 3.0f
      }
    | 4 -> {
        Kind = ContextCompaction
        Radius = 2.35f
        TelegraphSec = 1.0f
        ActiveSec = 2.9f
        DrainRate = 19.0<Stamina / Seconds>
        SlowFactor = 0.75f
        CooldownSec = 2.9f
      }
    | 5 -> {
        Kind = MaxEffortOverclock
        Radius = 2.45f
        TelegraphSec = 0.95f
        ActiveSec = 3.1f
        DrainRate = 24.0<Stamina / Seconds>
        SlowFactor = 0.82f
        CooldownSec = 2.6f
      }
    | _ ->
      if castToggle % 2 = 0 then
        {
          Kind = MoralLectureAura
          Radius = 2.8f
          TelegraphSec = 0.95f
          ActiveSec = 3.2f
          DrainRate = 26.0<Stamina / Seconds>
          SlowFactor = 0.70f
          CooldownSec = 2.4f
        }
      else
        {
          Kind = RegulatoryCaptureField
          Radius = 2.3f
          TelegraphSec = 0.85f
          ActiveSec = 3.0f
          DrainRate = 30.0<Stamina / Seconds>
          SlowFactor = 0.65f
          CooldownSec = 2.4f
        }

  let init() : DebuffsModel = DebuffsModel()

  let clear(model: DebuffsModel) : unit =
    for i in 0 .. model.Slots.Length - 1 do
      model.Slots[i].Active <- false

    model.CastCooldown <- 1.6f
    model.CastToggle <- 0
    model.DrainPerSec.Set 0.0<Stamina / Seconds>
    model.MoveSpeedMultiplier.Set 1.0f
    model.ActiveDebuffName.Set ValueNone
    model.HazardsSnapshot.Set [||]

  let spawnHazard(pos: Vector2, spec: DebuffSpec, model: DebuffsModel) : unit =
    let mutable slotIdx = -1

    for i in 0 .. model.Slots.Length - 1 do
      if slotIdx < 0 && not model.Slots[i].Active then
        slotIdx <- i

    if slotIdx >= 0 then
      model.Slots[slotIdx] <-
        {
          Active = true
          Kind = spec.Kind
          Pos = pos
          Radius = spec.Radius
          Age = 0f
          TelegraphSec = spec.TelegraphSec
          ActiveSec = spec.ActiveSec
          DrainRate = spec.DrainRate
          SlowFactor = spec.SlowFactor
          ActivatedEmitted = false
        }

  let tick(args: DebuffTickArgs, model: DebuffsModel) : DebuffEvent list =
    let dt = max 0f args.Dt
    let mutable events: DebuffEvent list = []

    if args.BossAlive then
      model.CastCooldown <- model.CastCooldown - dt

      if model.CastCooldown <= 0f then
        let spec = specForStage(args.Stage, model.CastToggle)
        model.CastToggle <- model.CastToggle + 1
        model.CastCooldown <- spec.CooldownSec

        let target = IsoMath.clampToArena(args.PartyPos, args.ArenaSize, 1.85f)
        spawnHazard(target, spec, model)

        // Stage 6+ bosses cast a staggered secondary ring for swarm pressure.
        if int args.Stage.Index >= 5 then
          let ox = if model.CastToggle % 2 = 0 then 2.4f else -2.4f
          let oy = if model.CastToggle % 2 = 0 then -1.6f else 1.6f
          let offset = Vector2(ox, oy)

          let secondary =
            IsoMath.clampToArena(args.PartyPos + offset, args.ArenaSize, 1.85f)

          spawnHazard(secondary, spec, model)
    else
      model.CastCooldown <- min model.CastCooldown 1.4f

    let mutable totalDrain = 0.0<Stamina / Seconds>
    let mutable minSpeedMult = 1.0f
    let mutable activeLabel: string voption = ValueNone
    let mutable liveCount = 0

    for i in 0 .. model.Slots.Length - 1 do
      if model.Slots[i].Active then
        let mutable s = model.Slots[i]
        s.Age <- s.Age + dt
        let totalLife = s.TelegraphSec + s.ActiveSec

        if s.Age >= totalLife then
          s.Active <- false
        else
          let isLive = s.Age >= s.TelegraphSec

          if isLive && not s.ActivatedEmitted then
            s.ActivatedEmitted <- true
            events <- HazardActivated(s.Pos, s.Kind) :: events

          if isLive then
            let distSq = Vector2.DistanceSquared(args.PartyPos, s.Pos)

            if distSq <= s.Radius * s.Radius then
              totalDrain <- totalDrain + s.DrainRate
              minSpeedMult <- min minSpeedMult s.SlowFactor
              activeLabel <- ValueSome(labelOf s.Kind)

          liveCount <- liveCount + 1

        model.Slots[i] <- s

    let views =
      if liveCount = 0 then
        [||]
      else
        let arr = Array.zeroCreate<HazardZoneView> liveCount
        let mutable w = 0

        for i in 0 .. model.Slots.Length - 1 do
          let s = model.Slots[i]

          if s.Active then
            let isLive = s.Age >= s.TelegraphSec

            let progress =
              if isLive then
                Math.Clamp(
                  (s.Age - s.TelegraphSec) / max 0.01f s.ActiveSec,
                  0f,
                  1f
                )
              else
                Math.Clamp(s.Age / max 0.01f s.TelegraphSec, 0f, 1f)

            arr[w] <- {
              Kind = s.Kind
              Pos = s.Pos
              Radius = s.Radius
              Progress = progress
              IsActive = isLive
              SlowsParty = s.SlowFactor < 0.99f
            }

            w <- w + 1

        arr

    model.DrainPerSec.UpdateTo totalDrain |> ignore
    model.MoveSpeedMultiplier.UpdateTo minSpeedMult |> ignore
    model.ActiveDebuffName.UpdateTo activeLabel |> ignore
    model.HazardsSnapshot.Set views
    events

  let tryFindNearestHazardPos
    (partyPos: Vector2, maxDist: float32, model: DebuffsModel)
    : Vector2 voption =
    let maxDistSq = maxDist * maxDist
    let mutable bestDistSq = maxDistSq
    let mutable best = ValueNone

    for i in 0 .. model.Slots.Length - 1 do
      let s = model.Slots[i]

      if s.Active then
        let dSq = Vector2.DistanceSquared(partyPos, s.Pos)

        if dSq <= bestDistSq then
          bestDistSq <- dSq
          best <- ValueSome s.Pos

    best
