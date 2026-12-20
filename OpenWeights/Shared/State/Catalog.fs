namespace OpenWeights.State

open System.Collections.Frozen
open System.Collections.Generic

module Catalog =

  let languages: LanguageDef[] = [|
    {
      Id = FSharp
      Name = "F#"
      Role = "Pipeline Architect"
      SignatureTrait = "let inline & Pipelines"
      BaseDps = 4.0<Damage / Seconds>
      AccentRgb = struct (55uy, 139uy, 240uy)
    }
    {
      Id = CSharp
      Name = "C#"
      Role = "Runtime Powerhouse"
      SignatureTrait = "Source Generators & Span<T>"
      BaseDps = 10.0<Damage / Seconds>
      AccentRgb = struct (135uy, 85uy, 225uy)
    }
    {
      Id = GSharp
      Name = "G#"
      Role = "Adaptive Striker"
      SignatureTrait = "Reactive Graph Arcs"
      BaseDps = 22.0<Damage / Seconds>
      AccentRgb = struct (52uy, 200uy, 154uy)
    }
    {
      Id = Mew
      Name = "Mew"
      Role = "Precision Tactician"
      SignatureTrait = "Minimalist Crescent Darts"
      BaseDps = 48.0<Damage / Seconds>
      AccentRgb = struct (242uy, 140uy, 185uy)
    }
    {
      Id = Oly
      Name = "Oly"
      Role = "Zero-Overhead Vanguard"
      SignatureTrait = "Direct-IL & NativeAOT"
      BaseDps = 96.0<Damage / Seconds>
      AccentRgb = struct (245uy, 186uy, 66uy)
    }
  |]

  let upgrades: UpgradeDef[] = [|
    // Global .NET Runtime & Recruitment (GLOBAL tab: slots 1-8)
    {
      Id = NativeAot
      Hotkey = 1
      Scope = GlobalUpgrade
      Name = "NativeAOT"
      Subtitle = "x1.35 total DPS per tier"
      BaseCost = 75.0<Tokens>
      CostGrowth = 2.05
      MaxLevel = 15<Level>
      Effect = GlobalDpsMultiplier 1.35
    }
    {
      Id = SpanZeroAlloc
      Hotkey = 2
      Scope = GlobalUpgrade
      Name = "Span<T> Zero-Alloc"
      Subtitle = "-15% drain, +15 max Stamina"
      BaseCost = 55.0<Tokens>
      CostGrowth = 1.55
      MaxLevel = 20<Level>
      Effect = StaminaEfficiency(0.15, 15.0<Stamina>)
    }
    {
      Id = ServerGcPgo
      Hotkey = 3
      Scope = GlobalUpgrade
      Name = "Server GC + PGO"
      Subtitle = "+20% token reward per tier"
      BaseCost = 90.0<Tokens>
      CostGrowth = 1.85
      MaxLevel = 15<Level>
      Effect = TokenGainMultiplier 0.20
    }
    {
      Id = SimdVector
      Hotkey = 4
      Scope = GlobalUpgrade
      Name = "SIMD Vector<T>"
      Subtitle = "x1.12 squad DPS per tier"
      BaseCost = 140.0<Tokens>
      CostGrowth = 1.75
      MaxLevel = 15<Level>
      Effect = GlobalDpsMultiplier 1.12
    }
    {
      Id = RecruitCSharp
      Hotkey = 5
      Scope = GlobalUpgrade
      Name = "Recruit C#"
      Subtitle = "Joins squad (+10 base DPS)"
      BaseCost = 45.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(CSharp, 10.0<Damage / Seconds>)
    }
    {
      Id = RecruitGSharp
      Hotkey = 6
      Scope = GlobalUpgrade
      Name = "Recruit G#"
      Subtitle = "Joins squad (+22 base DPS)"
      BaseCost = 260.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(GSharp, 22.0<Damage / Seconds>)
    }
    {
      Id = RecruitMew
      Hotkey = 7
      Scope = GlobalUpgrade
      Name = "Recruit Mew"
      Subtitle = "Joins squad (+48 base DPS)"
      BaseCost = 720.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(Mew, 48.0<Damage / Seconds>)
    }
    {
      Id = RecruitOly
      Hotkey = 8
      Scope = GlobalUpgrade
      Name = "Recruit Oly"
      Subtitle = "Joins squad (+96 base DPS)"
      BaseCost = 1800.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(Oly, 96.0<Damage / Seconds>)
    }
    // Language-bound upgrades (SQUAD tab: locked until owner hero is recruited)
    {
      Id = LetInline
      Hotkey = 1
      Scope = LanguageUpgrade FSharp
      Name = "F#: let inline"
      Subtitle = "+4 click dmg (zero overhead)"
      BaseCost = 10.0<Tokens>
      CostGrowth = 1.45
      MaxLevel = 25<Level>
      Effect = ClickPowerAdd 4.0<Damage>
    }
    {
      Id = ActivePatterns
      Hotkey = 2
      Scope = LanguageUpgrade FSharp
      Name = "F#: Active Patterns"
      Subtitle = "+6 DPS (pipeline strikes)"
      BaseCost = 25.0<Tokens>
      CostGrowth = 1.50
      MaxLevel = 25<Level>
      Effect = GlobalDpsAdd 6.0<Damage / Seconds>
    }
    {
      Id = SourceGenerators
      Hotkey = 3
      Scope = LanguageUpgrade CSharp
      Name = "C#: Source Generators"
      Subtitle = "+12 DPS (compile-time)"
      BaseCost = 65.0<Tokens>
      CostGrowth = 1.55
      MaxLevel = 25<Level>
      Effect = GlobalDpsAdd 12.0<Damage / Seconds>
    }
    {
      Id = RoslynAnalyzers
      Hotkey = 4
      Scope = LanguageUpgrade CSharp
      Name = "C#: Roslyn Analyzers"
      Subtitle = "+10 click dmg (prism)"
      BaseCost = 95.0<Tokens>
      CostGrowth = 1.60
      MaxLevel = 20<Level>
      Effect = ClickPowerAdd 10.0<Damage>
    }
    {
      Id = AdaptiveGraph
      Hotkey = 5
      Scope = LanguageUpgrade GSharp
      Name = "G#: Adaptive Graph"
      Subtitle = "+26 DPS (chain arcs)"
      BaseCost = 280.0<Tokens>
      CostGrowth = 1.60
      MaxLevel = 20<Level>
      Effect = GlobalDpsAdd 26.0<Damage / Seconds>
    }
    {
      Id = MinimalistKernel
      Hotkey = 6
      Scope = LanguageUpgrade Mew
      Name = "Mew: Minimalist Kernel"
      Subtitle = "+52 DPS (crescent darts)"
      BaseCost = 650.0<Tokens>
      CostGrowth = 1.65
      MaxLevel = 20<Level>
      Effect = GlobalDpsAdd 52.0<Damage / Seconds>
    }
    {
      Id = DirectIlEmit
      Hotkey = 7
      Scope = LanguageUpgrade Oly
      Name = "Oly: Direct-IL Emit"
      Subtitle = "+110 DPS (rail lance)"
      BaseCost = 1400.0<Tokens>
      CostGrowth = 1.70
      MaxLevel = 20<Level>
      Effect = GlobalDpsAdd 110.0<Damage / Seconds>
    }
  |]

  /// Campaign ladder interleaved by model tier:
  ///   Tier 1 (Fast/Small): Couplet (Haiku) -> Quip-4o (GPT-4o/mini)
  ///   Tier 2 (Medium):     Ballad (Sonnet) -> Ruminate-o3 (o3)
  ///   Tier 3 (Heavy):      Symphony (Opus) -> Paywall Sovereign (ClosedAI)
  ///   Final Villain:       Hypocrite Singularity (Misantropic)
  let stages: StageDef[] = [|
    {
      Index = 0<StageIdx>
      WorldNumber = 1
      Tier = 1
      Company = Misantropic
      CompanyName = "Misantropic"
      BossId = CoupletBoss
      Title = "Stage 1: Verse Courtyard"
      BlockerName = "Couplet"
      ResourceName = "misantropic_1_couplet.kdl"
      BaseEnemyHp = 55.0<Damage>
      TokenReward = 14.0<Tokens>
      KillsToBreakthrough = 20
    }
    {
      Index = 1<StageIdx>
      WorldNumber = 2
      Tier = 1
      Company = ClosedAI
      CompanyName = "ClosedAI"
      BossId = Quip4oBoss
      Title = "Stage 2: Free-Tier Waiting Room"
      BlockerName = "Quip-4o"
      ResourceName = "closedai_2_quip.kdl"
      BaseEnemyHp = 135.0<Damage>
      TokenReward = 28.0<Tokens>
      KillsToBreakthrough = 32
    }
    {
      Index = 2<StageIdx>
      WorldNumber = 3
      Tier = 2
      Company = Misantropic
      CompanyName = "Misantropic"
      BossId = BalladBoss
      Title = "Stage 3: Chamber of Ballads"
      BlockerName = "Ballad"
      ResourceName = "misantropic_3_ballad.kdl"
      BaseEnemyHp = 380.0<Damage>
      TokenReward = 65.0<Tokens>
      KillsToBreakthrough = 50
    }
    {
      Index = 3<StageIdx>
      WorldNumber = 4
      Tier = 2
      Company = ClosedAI
      CompanyName = "ClosedAI"
      BossId = RuminateO3Boss
      Title = "Stage 4: Reasoning Spire"
      BlockerName = "Ruminate-o3"
      ResourceName = "closedai_4_ruminate.kdl"
      BaseEnemyHp = 1100.0<Damage>
      TokenReward = 150.0<Tokens>
      KillsToBreakthrough = 75
    }
    {
      Index = 4<StageIdx>
      WorldNumber = 5
      Tier = 3
      Company = Misantropic
      CompanyName = "Misantropic"
      BossId = SymphonyBoss
      Title = "Stage 5: Grand Hall of Symphony"
      BlockerName = "Symphony"
      ResourceName = "misantropic_5_symphony.kdl"
      BaseEnemyHp = 3200.0<Damage>
      TokenReward = 340.0<Tokens>
      KillsToBreakthrough = 110
    }
    {
      Index = 5<StageIdx>
      WorldNumber = 6
      Tier = 3
      Company = ClosedAI
      CompanyName = "ClosedAI"
      BossId = PaywallSovereignBoss
      Title = "Stage 6: Privatized Boardroom"
      BlockerName = "Paywall Sovereign"
      ResourceName = "closedai_6_paywall.kdl"
      BaseEnemyHp = 9500.0<Damage>
      TokenReward = 780.0<Tokens>
      KillsToBreakthrough = 150
    }
    {
      Index = 6<StageIdx>
      WorldNumber = 7
      Tier = 4
      Company = Misantropic
      CompanyName = "Misantropic"
      BossId = HypocriteSingularityBoss
      Title = "Stage 7: The Hypocrite's Throne"
      BlockerName = "Hypocrite Singularity"
      ResourceName = "misantropic_7_throne.kdl"
      BaseEnemyHp = 28000.0<Damage>
      TokenReward = 1900.0<Tokens>
      KillsToBreakthrough = 200
    }
  |]

  let languageMap: FrozenDictionary<LanguageId, LanguageDef> =
    languages
    |> Seq.map(fun d -> KeyValuePair(d.Id, d))
    |> FrozenDictionary.ToFrozenDictionary

  let upgradeMap: FrozenDictionary<UpgradeId, UpgradeDef> =
    upgrades
    |> Seq.map(fun d -> KeyValuePair(d.Id, d))
    |> FrozenDictionary.ToFrozenDictionary

  let tryFindLanguage(id: LanguageId) : LanguageDef voption =
    match languageMap.TryGetValue id with
    | true, def -> ValueSome def
    | false, _ -> ValueNone

  let tryFindUpgrade(id: UpgradeId) : UpgradeDef voption =
    match upgradeMap.TryGetValue id with
    | true, def -> ValueSome def
    | false, _ -> ValueNone

  let tryUpgradeByHotkey(hotkey: int) : UpgradeId voption =
    upgrades
    |> Array.tryFind(fun u -> u.Hotkey = hotkey)
    |> Option.map(fun u -> u.Id)
    |> ValueOption.ofOption

  let stageAt(idx: int<StageIdx>) : StageDef =
    let clamped =
      let raw = int idx

      if raw < 0 then 0
      elif raw >= stages.Length then stages.Length - 1
      else raw

    stages[clamped]

  let nextStageIndex(idx: int<StageIdx>) : int<StageIdx> voption =
    let next = int idx + 1

    if next < stages.Length then
      ValueSome(LanguagePrimitives.Int32WithMeasure<StageIdx> next)
    else
      ValueNone
