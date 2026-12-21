namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open Mibo.Layout
open OpenWeights.State

[<Struct>]
type MovementTickArgs = {
  Dt: float32
  Elapsed: float32
  ArenaSize: Vector2
  ArenaGrid: CellGrid2D<StageTile>
  NearestThreat: Vector2 voption
  NearestShard: Vector2 voption
  NearestHazard: Vector2 voption
  MoveSpeedMultiplier: float32
  FetchAllShards: bool
}

type PartyMovementModel
  (?position: Vector2, ?cameraPos: Vector2, ?mode: ControlMode) =
  member val Position = CVal.create(defaultArg position Vector2.Zero)
  member val CameraPos = CVal.create(defaultArg cameraPos Vector2.Zero)
  member val Facing = CVal.create 1f
  member val MoveScreenDir = CVal.create(Vector2(1f, 0f))
  member val MoveTarget = CVal.create<Vector2 voption> ValueNone
  member val HeldScreenDir = CVal.create Vector2.Zero
  member val IdleTimer = CVal.create 0f
  member val Mode = CVal.create(defaultArg mode ControlMode.AutoPilot)
  member val WalkPhase = CVal.create 0f
  member val IsMoving = CVal.create false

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

    PartyMovementModel(
      position = startPos,
      cameraPos = startPos,
      mode = ControlMode.Manual
    )

  let resetForLayout(layout: ArenaLayout, model: PartyMovementModel) : unit =
    let startPos = IsoMath.cellCenter layout.HeroAnchorCell
    model.Position.Set startPos
    model.CameraPos.Set startPos
    model.MoveTarget.Set ValueNone
    model.IsMoving.Set false

  let setHeldScreenDir(dir: Vector2, model: PartyMovementModel) : unit =
    model.HeldScreenDir.Set dir

    if dir.LengthSquared() > 0.0001f then
      model.MoveTarget.Set ValueNone
      model.IdleTimer.Set 0f
      model.Mode.Set ControlMode.Manual

  let setMoveTarget
    (worldPos: Vector2, arenaSize: Vector2, model: PartyMovementModel)
    : unit =
    let clamped = IsoMath.clampToArena(worldPos, arenaSize, ArenaMargin)
    model.MoveTarget.Set(ValueSome clamped)
    model.IdleTimer.Set 0f
    model.Mode.Set ControlMode.Manual

  let toggleMode(model: PartyMovementModel) : ControlMode =
    let next =
      match AVal.getValue model.Mode with
      | Manual ->
        model.MoveTarget.Set ValueNone
        model.IdleTimer.Set AutoMoveDelay
        AutoPilot
      | AutoPilot ->
        model.IdleTimer.Set 0f
        Manual

    model.Mode.Set next
    next

  let computeAutoWaypoint
    (args: MovementTickArgs, currentPos: Vector2)
    : Vector2 =
    // When stage is cleared in Auto-Pilot FARM mode, sweep every dropped shard on the map.
    match args.FetchAllShards, args.NearestShard with
    | true, ValueSome shard ->
      IsoMath.clampToArena(shard, args.ArenaSize, ArenaMargin)
    | _ ->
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
        args.NearestThreat
        |> ValueOption.map(fun threat ->
          let away = currentPos - threat
          let dist = away.Length()

          if dist > 0.001f && dist < 3.6f then
            Vector2.Normalize away * ((3.6f - dist) * 0.85f)
          else
            Vector2.Zero)
        |> ValueOption.defaultValue Vector2.Zero

      let shardBias =
        args.NearestShard
        |> ValueOption.map(fun shard ->
          let toShard = shard - currentPos
          let dist = toShard.Length()

          if dist > 0.05f && dist < 4.5f then
            Vector2.Normalize toShard * 1.1f
          else
            Vector2.Zero)
        |> ValueOption.defaultValue Vector2.Zero

      let hazardBias =
        args.NearestHazard
        |> ValueOption.map(fun hz ->
          let away = currentPos - hz
          let dist = away.Length()

          if dist > 0.001f && dist < 3.4f then
            Vector2.Normalize away * ((3.4f - dist) * 1.45f)
          else
            Vector2.Zero)
        |> ValueOption.defaultValue Vector2.Zero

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

            let sweepStep =
              if args.FetchAllShards && args.NearestShard.IsSome then
                moveStep * 0.92f
              else
                autoStep

            let step = stepToward(pos, waypoint, sweepStep)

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

    let slidPos =
      IsoMath.resolveObstacles(outcome.Position, 0.55f, args.ArenaGrid)

    let clampedPos = IsoMath.clampToArena(slidPos, args.ArenaSize, ArenaMargin)

    // Smooth follow camera tracks the party across large 36x36-48x48 arenas.
    let curCam = AVal.getValue model.CameraPos
    let alpha = 1f - MathF.Exp(-6.5f * dt)
    let nextCam = Vector2.Lerp(curCam, clampedPos, alpha)

    let screenVelX = outcome.Direction.X - outcome.Direction.Y

    if abs screenVelX > 0.05f then
      model.Facing.Set(if screenVelX >= 0f then 1f else -1f)

    let isMoving = outcome.Direction.LengthSquared() > 0.0025f

    if isMoving then
      let screenDir = IsoMath.worldDirToScreenDir outcome.Direction

      if screenDir.LengthSquared() > 0.0001f then
        model.MoveScreenDir.Set screenDir

      let rate = if outcome.Mode = AutoPilot then 6.5f else 9.0f
      let phase = AVal.getValue model.WalkPhase + dt * rate
      model.WalkPhase.Set phase

    model.IsMoving.Set isMoving
    model.Position.Set clampedPos
    model.CameraPos.Set nextCam
    model.Mode.Set outcome.Mode
    model.IdleTimer.Set outcome.IdleTimer
    model.MoveTarget.Set outcome.Target
