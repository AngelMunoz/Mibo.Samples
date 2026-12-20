namespace OpenWeights.State

open System.Numerics
open Mibo.Layout

[<Measure>]
type Tokens

[<Measure>]
type Damage

[<Measure>]
type Seconds

[<Measure>]
type Level

[<Measure>]
type StageIdx

[<Measure>]
type Stamina

[<Struct>]
type LanguageId =
  | FSharp
  | CSharp
  | GSharp
  | Mew
  | Oly

[<Struct>]
type CompanyId =
  | ClosedAI
  | Misantropic

[<Struct>]
type BossId =
  | CoupletBoss
  | Quip4oBoss
  | BalladBoss
  | RuminateO3Boss
  | SymphonyBoss
  | PaywallSovereignBoss
  | HypocriteSingularityBoss

[<Struct>]
type ControlMode =
  | Manual
  | AutoPilot

[<Struct>]
type EnemyKind =
  | SwarmChaser
  | SwarmShield
  | StageBoss

[<Struct>]
type UpgradeId =
  | NativeAot
  | SpanZeroAlloc
  | ServerGcPgo
  | SimdVector
  | RecruitCSharp
  | RecruitGSharp
  | RecruitMew
  | RecruitOly
  | LetInline
  | ActivePatterns
  | SourceGenerators
  | RoslynAnalyzers
  | AdaptiveGraph
  | MinimalistKernel
  | DirectIlEmit

[<Struct>]
type UpgradeScope =
  | GlobalUpgrade
  | LanguageUpgrade of owner: LanguageId

[<Struct>]
type AutoBuyPolicy =
  | ManualOnly
  | RecruitFirst
  | GlobalFirst
  | CheapestFirst
  | FocusLanguage of lang: LanguageId
  | SurvivalFirst
  | RandomAffordable

[<Struct>]
type TrayTab =
  | GlobalTab
  | SquadTab
  | AutoTab

[<Struct>]
type UpgradeEffect =
  | ClickPowerAdd of clickDamage: float<Damage>
  | GlobalDpsAdd of dpsBonus: float<Damage / Seconds>
  | GlobalDpsMultiplier of factor: float
  | TokenGainMultiplier of factor: float
  | StaminaEfficiency of
    drainReductionPerLevel: float *
    maxStaminaBonus: float<Stamina>
  | RecruitHero of hero: LanguageId * heroDps: float<Damage / Seconds>

[<Struct>]
type StageTile =
  | Floor
  | PatternFloor
  | Conduit
  | HeroPad
  | EdgeGate
  | Pillar
  | BossGate
  | BarrierStrip

type LanguageDef = {
  Id: LanguageId
  Name: string
  Role: string
  SignatureTrait: string
  BaseDps: float<Damage / Seconds>
  AccentRgb: struct (byte * byte * byte)
}

type UpgradeDef = {
  Id: UpgradeId
  Hotkey: int
  Scope: UpgradeScope
  Name: string
  Subtitle: string
  BaseCost: float<Tokens>
  CostGrowth: float
  MaxLevel: int<Level>
  Effect: UpgradeEffect
}

type StageDef = {
  Index: int<StageIdx>
  WorldNumber: int
  Tier: int
  Company: CompanyId
  CompanyName: string
  BossId: BossId
  Title: string
  BlockerName: string
  ResourceName: string
  BaseEnemyHp: float<Damage>
  TokenReward: float<Tokens>
  KillsToBreakthrough: int
}

type ArenaLayout = {
  StageTitle: string
  Width: int
  Height: int
  Backdrop: CellGrid2D<StageTile>
  Arena: CellGrid2D<StageTile>
  HeroAnchorCell: struct (int * int)
  BossAnchorCell: struct (int * int)
  SpawnGateCells: struct (int * int)[]
  ObstacleCells: struct (int * int)[]
}

[<Struct>]
type EnemyView = {
  Id: int
  Kind: EnemyKind
  Pos: Vector2
  HpRatio: float32
  Hp: float<Damage>
  MaxHp: float<Damage>
  HitFlash: float32
  Facing: float32
}

[<Struct>]
type ProjectileView = {
  Lang: LanguageId
  Pos: Vector2
  Dir: Vector2
  Radius: float32
}

[<Struct>]
type BeamArcView = {
  Lang: LanguageId
  FromPos: Vector2
  ToPos: Vector2
  LifeRatio: float32
}

[<Struct>]
type TokenShardView = {
  Pos: Vector2
  Amount: float<Tokens>
  Age: float32
}

type StageLoadError =
  | ResourceMissing of resourceName: string
  | MarkupFailed of stageName: string * detail: string
  | MissingLayer of layerName: string

type PurchaseError =
  | UnknownUpgrade of upgradeId: UpgradeId
  | HeroLocked of requiredHero: LanguageId
  | MaxLevelReached of upgradeId: UpgradeId
  | InsufficientTokens of required: float<Tokens> * available: float<Tokens>

[<Struct>]
type EconomyEvent =
  | UpgradePurchased of upgradeId: UpgradeId * newLevel: int<Level>
  | HeroRecruited of hero: LanguageId

[<Struct>]
type SwarmEvent =
  | EnemyKilled of pos: Vector2 * reward: float<Tokens> * isBoss: bool
  | BossSpawned of stageIdx: int<StageIdx>
  | StageCleared of stageIdx: int<StageIdx>
  | ShardCollected of amount: float<Tokens>
  | StageAdvanced of newStageIdx: int<StageIdx>

[<Struct>]
type StaminaEvent = | StaminaExhausted

[<Struct>]
type DebuffKind =
  | FreeTierCap
  | EndlessThinkingLoop
  | WeeklyQuotaDepleted
  | PoliteRefusalZone
  | ContextCompaction
  | RefusalPolicy
  | MoralLectureAura
  | RegulatoryCaptureField

[<Struct>]
type HazardZoneView = {
  Kind: DebuffKind
  Pos: Vector2
  Radius: float32
  Progress: float32
  IsActive: bool
  SlowsParty: bool
}

[<Struct>]
type ParticleView = {
  Pos: Vector2
  HeightPx: float32
  SizePx: float32
  LifeRatio: float32
  Rgb: struct (byte * byte * byte)
}

[<Struct>]
type FloatingTextView = {
  Pos: Vector2
  HeightPx: float32
  Text: string
  LifeRatio: float32
  Rgb: struct (byte * byte * byte)
}

[<Struct>]
type DebuffEvent = HazardActivated of pos: Vector2 * kind: DebuffKind

[<Struct>]
type ProjectileHit = {
  EnemyIndex: int
  Damage: float<Damage>
  Stage: StageDef
}

type SwarmQuery = {
  EnemyCount: unit -> int
  EnemyIdAt: int -> int
  EnemyAliveAt: int -> bool
  EnemyPosAt: int -> Vector2
  EnemyRadiusAt: int -> float32
  TryFindNearestEnemy: Vector2 * float32 -> int voption
  TryFindNearestEnemyPos: Vector2 * float32 -> Vector2 voption
  TryFindNextChainEnemy: Vector2 * int -> int voption
}

module UpgradeTray =
  [<Literal>]
  let TopY = 602f

  [<Literal>]
  let TabY = 568f

  [<Literal>]
  let TabH = 26f

  [<Literal>]
  let CardW = 300f

  [<Literal>]
  let CardH = 70f

  [<Literal>]
  let ColStride = 312f

  [<Literal>]
  let RowStride = 78f

  [<Literal>]
  let LeftMargin = 20f

  let tabBounds(index: int) : struct (float32 * float32 * float32 * float32) =
    let w = 136f
    let stride = 144f
    struct (LeftMargin + float32 index * stride, TabY, w, TabH)

  let tryHitTab(screenPos: Vector2) : TrayTab voption =
    let tabs = [| GlobalTab; SquadTab; AutoTab |]
    let mutable found = ValueNone

    for i in 0 .. tabs.Length - 1 do
      if found.IsNone then
        let struct (x, y, w, h) = tabBounds i

        if
          screenPos.X >= x
          && screenPos.X <= x + w
          && screenPos.Y >= y
          && screenPos.Y <= y + h
        then
          found <- ValueSome tabs[i]

    found

  let cardBounds(index: int) : struct (float32 * float32 * float32 * float32) =
    let col = index % 4
    let row = index / 4
    let cx = LeftMargin + float32 col * ColStride
    let cy = TopY + float32 row * RowStride
    struct (cx, cy, CardW, CardH)

  let tryHitCardIndex (screenPos: Vector2) (cardCount: int) : int voption =
    let mutable found = ValueNone
    let mutable idx = 0

    while found.IsNone && idx < cardCount do
      let struct (x, y, w, h) = cardBounds idx

      if
        screenPos.X >= x
        && screenPos.X <= x + w
        && screenPos.Y >= y
        && screenPos.Y <= y + h
      then
        found <- ValueSome idx

      idx <- idx + 1

    found
