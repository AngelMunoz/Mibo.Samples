namespace OpenWeights.State

open System.Numerics
open Mibo.Adaptive

module Frame =

  type RenderFrame = {
    Elapsed: float32
    Tokens: float<Tokens>
    TotalDps: float<Damage / Seconds>
    ClickPower: float<Damage>
    Stage: StageDef
    Arena: ArenaLayout
    PartyPos: Vector2
    CameraPos: Vector2
    PartyFacing: float32
    MoveTarget: Vector2 voption
    ControlMode: ControlMode
    IdleTimer: float32
    WalkPhase: float32
    EnemyHp: float<Damage>
    EnemyMaxHp: float<Damage>
    EnemyHpRatio: float32
    KillsInStage: int
    TotalKills: int
    CanBreakthrough: bool
    HitFlash: float32
    AttackPulse: float32
    ActiveHeroes: LanguageDef[]
    UpgradeCards: UpgradeCardSnapshot[]
    StatusBanner: string
  }

  let force(getState: unit -> State) : unit -> RenderFrame =
    fun () ->
      let state = getState()
      let p = state.Projections

      {
        Elapsed = AVal.getValue state.Elapsed
        Tokens = AVal.getValue state.Economy.Tokens
        TotalDps = AVal.getValue p.TotalDps
        ClickPower = AVal.getValue p.ClickPower
        Stage = AVal.getValue p.CurrentStage
        Arena = AVal.getValue state.Arena
        PartyPos = AVal.getValue state.Movement.Position
        CameraPos = AVal.getValue state.Movement.CameraPos
        PartyFacing = AVal.getValue state.Movement.Facing
        MoveTarget = AVal.getValue state.Movement.MoveTarget
        ControlMode = AVal.getValue state.Movement.Mode
        IdleTimer = AVal.getValue state.Movement.IdleTimer
        WalkPhase = AVal.getValue state.Movement.WalkPhase
        EnemyHp = AVal.getValue state.Combat.EnemyHp
        EnemyMaxHp = AVal.getValue state.Combat.EnemyMaxHp
        EnemyHpRatio = AVal.getValue p.EnemyHpRatio
        KillsInStage = AVal.getValue state.Combat.KillsInStage
        TotalKills = AVal.getValue state.Combat.TotalKills
        CanBreakthrough = AVal.getValue p.CanBreakthrough
        HitFlash = AVal.getValue state.Combat.HitFlash
        AttackPulse = AVal.getValue state.Combat.AttackPulse
        ActiveHeroes = AVal.getValue p.ActiveHeroes
        UpgradeCards = AVal.getValue p.UpgradeCards
        StatusBanner = AVal.getValue state.StatusBanner
      }
