namespace OpenWeights.State

open System.Numerics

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

  val force: getState: (unit -> State) -> unit -> RenderFrame
