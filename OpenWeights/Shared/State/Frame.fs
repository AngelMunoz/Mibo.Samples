namespace OpenWeights.State

open System.Numerics
open Mibo.Adaptive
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

  let force(getState: unit -> State) : unit -> RenderFrame =
    fun () ->
      let state = getState()
      let p = state.Projections

      {
        Elapsed = AVal.getValue state.Elapsed
        TransitionAlpha = AVal.getValue state.TransitionAlpha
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
        IsMoving = AVal.getValue state.Movement.IsMoving
        AttackPulse = AVal.getValue state.Swarms.AttackPulse
        HeroFacings = AVal.getValue state.Projectiles.HeroFacingsSnapshot
        HeroAttackPulses =
          AVal.getValue state.Projectiles.HeroAttackPulsesSnapshot
        Stamina = AVal.getValue state.Stamina.Current
        MaxStamina = AVal.getValue p.MaxStamina
        StaminaRatio = AVal.getValue p.StaminaRatio
        StaminaDrainPerSec = AVal.getValue state.Stamina.DrainPerSec
        RebootCount = AVal.getValue state.Stamina.RebootCount
        RebootFlash = AVal.getValue state.Stamina.RebootFlash
        KillsInStage = AVal.getValue state.Swarms.KillsInStage
        TotalKills = AVal.getValue state.Swarms.TotalKills
        BossSpawned = AVal.getValue state.Swarms.BossSpawned
        BossAlive = AVal.getValue state.Swarms.CurrentBossAlive
        BossHp = AVal.getValue state.Swarms.CurrentBossHp
        BossMaxHp = AVal.getValue state.Swarms.CurrentBossMaxHp
        BossHpRatio = AVal.getValue p.BossHpRatio
        StageCleared = AVal.getValue state.Swarms.StageCleared
        CanBreakthrough = AVal.getValue p.CanBreakthrough
        CanPrestige = AVal.getValue p.CanPrestige
        PendingShards = AVal.getValue p.PendingShards
        OpenRsiCount = AVal.getValue p.OpenRsiCount
        OpenWeightShards = AVal.getValue p.OpenWeightShards
        AudioMuted = AVal.getValue state.Audio.Muted
        ActiveTab = AVal.getValue state.Automation.ActiveTab
        AutoPolicy = AVal.getValue state.Automation.Policy
        AutoAdvance = AVal.getValue state.Automation.AutoAdvance
        TokenMultiplier = AVal.getValue p.TokenMultiplier
        Enemies = AVal.getValue state.Swarms.EnemiesSnapshot
        Projectiles = AVal.getValue state.Projectiles.ProjectilesSnapshot
        Beams = AVal.getValue state.Projectiles.BeamsSnapshot
        TokenShards = AVal.getValue state.Swarms.ShardsSnapshot
        Hazards = AVal.getValue state.Debuffs.HazardsSnapshot
        ActiveDebuffName = AVal.getValue state.Debuffs.ActiveDebuffName
        Particles = AVal.getValue state.Effects.ParticlesSnapshot
        FloatingTexts = AVal.getValue state.Effects.TextsSnapshot
        SkillSlots = AVal.getValue state.Skills.SlotsSnapshot
        SkillWaves = AVal.getValue state.Skills.WavesSnapshot
        ActiveHeroes = AVal.getValue p.ActiveHeroes
        UpgradeCards = AVal.getValue p.UpgradeCards
        GlobalCards = AVal.getValue p.GlobalCards
        SquadCards = AVal.getValue p.SquadCards
        StatusBanner = AVal.getValue state.StatusBanner
      }
