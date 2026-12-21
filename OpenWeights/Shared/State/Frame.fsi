namespace OpenWeights.State

open System.Numerics
open OpenWeights.State.Systems

module Frame =

  type RenderFrame = {
    Elapsed: float32
    TransitionAlpha: float32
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
    IsMoving: bool
    AttackPulse: float32
    HeroFacings: Vector2[]
    HeroAttackPulses: float32[]
    Stamina: float<Stamina>
    MaxStamina: float<Stamina>
    StaminaRatio: float32
    StaminaDrainPerSec: float<Stamina / Seconds>
    RebootCount: int
    RebootFlash: float32
    KillsInStage: int
    TotalKills: int
    BossSpawned: bool
    BossAlive: bool
    BossHp: float<Damage>
    BossMaxHp: float<Damage>
    BossHpRatio: float32
    StageCleared: bool
    CanBreakthrough: bool
    CanPrestige: bool
    PendingShards: int
    OpenRsiCount: int
    OpenWeightShards: int
    AudioMuted: bool
    ActiveTab: TrayTab
    AutoPolicy: AutoBuyPolicy
    AutoAdvance: bool
    TokenMultiplier: float
    Enemies: EnemyView[]
    Projectiles: ProjectileView[]
    Beams: BeamArcView[]
    TokenShards: TokenShardView[]
    Hazards: HazardZoneView[]
    ActiveDebuffName: string voption
    Particles: ParticleView[]
    FloatingTexts: FloatingTextView[]
    SkillSlots: SkillSlotView[]
    SkillWaves: SkillWaveView[]
    ActiveHeroes: LanguageDef[]
    UpgradeCards: UpgradeCardSnapshot[]
    GlobalCards: UpgradeCardSnapshot[]
    SquadCards: UpgradeCardSnapshot[]
    StatusBanner: string
  }

  val force: getState: (unit -> State) -> unit -> RenderFrame
