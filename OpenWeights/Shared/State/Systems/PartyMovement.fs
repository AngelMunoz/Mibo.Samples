namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type MovementTickArgs = {
  Dt: float32
  Elapsed: float32
  ArenaSize: Vector2
  NearestThreat: Vector2 voption
  NearestShard: Vector2 voption
  NearestHazard: Vector2 voption
  MoveSpeedMultiplier: float32
}

type PartyMovementModel() =
  member val Position = CVal.create Vector2.Zero with get, set
  member val CameraPos = CVal.create Vector2.Zero with get, set
  member val Facing = CVal.create 1f with get, set
  member val MoveTarget = CVal.create<Vector2 voption> ValueNone with get, set
  member val HeldScreenDir = CVal.create Vector2.Zero with get, set
  member val IdleTimer = CVal.create 0f with get, set
  member val Mode = CVal.create ControlMode.AutoPilot with get, set
  member val WalkPhase = CVal.create 0f with get, set

module PartyMovement =

  [<Literal>]
  let MoveSpeed = 4.4f

  [<Literal>]
  let AutoSpeed = 2.6f

  [<Literal>]
  let AutoMoveDelay = 2.5f

  [<Literal>]
  let ArenaMargin = 1.65f

  [<Literal>]
  let ArrivalRadius = 0.14f

  let init(layout: ArenaLayout) : PartyMovementModel =
    let startPos = IsoMath.cellCenter layout.HeroAnchorCell

    let arenaCenter =
      Vector2(float32 layout.Width * 0.5f, float32 layout.Height * 0.5f)

    let model = PartyMovementModel()
    model.Position.Set startPos
    model.CameraPos.Set(Vector2.Lerp(startPos, arenaCenter, 0.65f))
    model.Mode.Set ControlMode.Manual
    model.IdleTimer.Set 0f
    model

  let resetForLayout(layout: ArenaLayout, model: PartyMovementModel) : unit =
    let startPos = IsoMath.cellCenter layout.HeroAnchorCell

    let arenaCenter =
      Vector2(float32 layout.Width * 0.5f, float32 layout.Height * 0.5f)

    model.Position.UpdateTo startPos |> ignore

    model.CameraPos.UpdateTo(Vector2.Lerp(startPos, arenaCenter, 0.65f))
    |> ignore

    model.MoveTarget.UpdateTo ValueNone |> ignore

  let setHeldScreenDir(dir: Vector2, model: PartyMovementModel) : unit =
    model.HeldScreenDir.UpdateTo dir |> ignore

    if dir.LengthSquared() > 0.0001f then
      model.MoveTarget.UpdateTo ValueNone |> ignore
      model.IdleTimer.UpdateTo 0f |> ignore
      model.Mode.UpdateTo ControlMode.Manual |> ignore

  let setMoveTarget
    (worldPos: Vector2, arenaSize: Vector2, model: PartyMovementModel)
    : unit =
    let clamped = IsoMath.clampToArena(worldPos, arenaSize, ArenaMargin)
    model.MoveTarget.UpdateTo(ValueSome clamped) |> ignore
    model.IdleTimer.UpdateTo 0f |> ignore
    model.Mode.UpdateTo ControlMode.Manual |> ignore

  let toggleMode(model: PartyMovementModel) : ControlMode =
    let next =
      match AVal.getValue model.Mode with
      | Manual ->
        model.MoveTarget.UpdateTo ValueNone |> ignore
        model.IdleTimer.UpdateTo AutoMoveDelay |> ignore
        AutoPilot
      | AutoPilot ->
        model.IdleTimer.UpdateTo 0f |> ignore
        Manual

    model.Mode.UpdateTo next |> ignore
    next

  let computeAutoWaypoint
    (args: MovementTickArgs, currentPos: Vector2)
    : Vector2 =
    let center = args.ArenaSize * 0.5f
    let rx = max 1.5f (args.ArenaSize.X * 0.25f)
    let ry = max 1.5f (args.ArenaSize.Y * 0.23f)
    let t = args.Elapsed * 0.62f

    let orbit =
      Vector2(
        center.X + MathF.Sin t * rx,
        center.Y + MathF.Sin(t * 2f) * ry * 0.68f
      )

    let kiteBias =
      match args.NearestThreat with
      | ValueSome threat ->
        let away = currentPos - threat
        let dist = away.Length()

        if dist > 0.001f && dist < 3.6f then
          Vector2.Normalize away * ((3.6f - dist) * 0.85f)
        else
          Vector2.Zero
      | ValueNone -> Vector2.Zero

    let shardBias =
      match args.NearestShard with
      | ValueSome shard ->
        let toShard = shard - currentPos
        let dist = toShard.Length()

        if dist > 0.05f && dist < 4.5f then
          Vector2.Normalize toShard * 1.1f
        else
          Vector2.Zero
      | ValueNone -> Vector2.Zero

    let hazardBias =
      match args.NearestHazard with
      | ValueSome hz ->
        let away = currentPos - hz
        let dist = away.Length()

        if dist > 0.001f && dist < 3.4f then
          Vector2.Normalize away * ((3.4f - dist) * 1.45f)
        else
          Vector2.Zero
      | ValueNone -> Vector2.Zero

    let blended = orbit + kiteBias + shardBias + hazardBias
    IsoMath.clampToArena(blended, args.ArenaSize, ArenaMargin)

  [<Struct>]
  type StepResult = {
    Position: Vector2
    Direction: Vector2
    Arrived: bool
  }

  [<Struct>]
  type TickOutcome = {
    Position: Vector2
    Direction: Vector2
    Mode: ControlMode
    IdleTimer: float32
    Target: Vector2 voption
  }

  let stepToward
    (current: Vector2, target: Vector2, maxStep: float32)
    : StepResult =
    let delta = target - current
    let dist = delta.Length()

    if dist <= ArrivalRadius || dist <= maxStep then
      let dir = if dist > 0.0001f then delta / dist else Vector2.Zero

      {
        Position = target
        Direction = dir
        Arrived = true
      }
    else
      let dir = delta / dist

      {
        Position = current + dir * maxStep
        Direction = dir
        Arrived = false
      }

  let tick(args: MovementTickArgs, model: PartyMovementModel) : unit =
    let dt = max 0f args.Dt
    let pos = AVal.getValue model.Position
    let heldScreen = AVal.getValue model.HeldScreenDir
    let targetOpt = AVal.getValue model.MoveTarget
    let idle = AVal.getValue model.IdleTimer
    let currentMode = AVal.getValue model.Mode

    let hasHeld = heldScreen.LengthSquared() > 0.0001f

    let speedMult = max 0.4f (min 1.5f args.MoveSpeedMultiplier)
    let moveStep = MoveSpeed * speedMult * dt
    let autoStep = AutoSpeed * speedMult * dt

    let outcome =
      if hasHeld then
        let worldDir = IsoMath.screenDirToWorldDir heldScreen

        {
          Position = pos + worldDir * moveStep
          Direction = worldDir
          Mode = ControlMode.Manual
          IdleTimer = 0f
          Target = ValueNone
        }
      else
        match targetOpt with
        | ValueSome target ->
          let step = stepToward(pos, target, moveStep)

          {
            Position = step.Position
            Direction = step.Direction
            Mode = ControlMode.Manual
            IdleTimer = 0f
            Target = if step.Arrived then ValueNone else ValueSome target
          }
        | ValueNone ->
          let accumulatedIdle = idle + dt

          let mode =
            match currentMode with
            | AutoPilot -> AutoPilot
            | Manual when accumulatedIdle >= AutoMoveDelay -> AutoPilot
            | Manual -> Manual

          match mode with
          | AutoPilot ->
            let waypoint = computeAutoWaypoint(args, pos)
            let step = stepToward(pos, waypoint, autoStep)

            {
              Position = step.Position
              Direction = step.Direction
              Mode = AutoPilot
              IdleTimer = accumulatedIdle
              Target = ValueNone
            }
          | Manual -> {
              Position = pos
              Direction = Vector2.Zero
              Mode = Manual
              IdleTimer = accumulatedIdle
              Target = ValueNone
            }

    let clampedPos =
      IsoMath.clampToArena(outcome.Position, args.ArenaSize, ArenaMargin)

    // Smooth camera tracks a weighted blend of the hero and arena center so
    // the full bird's-eye isometric arena remains readable during movement.
    let arenaCenter = args.ArenaSize * 0.5f
    let desiredCam = Vector2.Lerp(clampedPos, arenaCenter, 0.55f)
    let curCam = AVal.getValue model.CameraPos
    let alpha = 1f - MathF.Exp(-6.0f * dt)
    let nextCam = Vector2.Lerp(curCam, desiredCam, alpha)

    let screenVelX = outcome.Direction.X - outcome.Direction.Y

    if abs screenVelX > 0.05f then
      model.Facing.UpdateTo(if screenVelX >= 0f then 1f else -1f) |> ignore

    if outcome.Direction.LengthSquared() > 0.0025f then
      let rate = if outcome.Mode = AutoPilot then 6.5f else 9.0f
      let phase = AVal.getValue model.WalkPhase + dt * rate
      model.WalkPhase.UpdateTo phase |> ignore

    model.Position.UpdateTo clampedPos |> ignore
    model.CameraPos.UpdateTo nextCam |> ignore
    model.Mode.UpdateTo outcome.Mode |> ignore
    model.IdleTimer.UpdateTo outcome.IdleTimer |> ignore
    model.MoveTarget.UpdateTo outcome.Target |> ignore
