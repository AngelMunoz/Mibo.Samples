namespace OpenWeights.State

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
type ControlMode =
  | Manual
  | AutoPilot

[<Struct>]
type UpgradeId =
  | LetInline
  | SourceGenerators
  | NativeAot
  | SpanZeroAlloc
  | RecruitCSharp
  | RecruitGSharp
  | RecruitMew
  | RecruitOly

[<Struct>]
type UpgradeEffect =
  | ClickPowerAdd of clickDamage: float<Damage>
  | GlobalDpsAdd of dpsBonus: float<Damage / Seconds>
  | GlobalDpsMultiplier of factor: float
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
  Company: CompanyId
  CompanyName: string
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

type StageLoadError =
  | ResourceMissing of resourceName: string
  | MarkupFailed of stageName: string * detail: string
  | MissingLayer of layerName: string

type PurchaseError =
  | UnknownUpgrade of upgradeId: UpgradeId
  | MaxLevelReached of upgradeId: UpgradeId
  | InsufficientTokens of required: float<Tokens> * available: float<Tokens>

[<Struct>]
type EconomyEvent =
  | UpgradePurchased of upgradeId: UpgradeId * newLevel: int<Level>
  | HeroRecruited of hero: LanguageId

[<Struct>]
type CombatEvent =
  | EnemyDefeated of reward: float<Tokens> * killsInStage: int
  | StageBarrierReady of stageIndex: int<StageIdx>
  | StageAdvanced of newStageIndex: int<StageIdx>
