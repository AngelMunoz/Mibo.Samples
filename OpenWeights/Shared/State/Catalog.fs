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
    {
      Id = LetInline
      Hotkey = 1
      Name = "let inline"
      Subtitle = "+4 click dmg (zero call overhead)"
      BaseCost = 10.0<Tokens>
      CostGrowth = 1.45
      MaxLevel = 25<Level>
      Effect = ClickPowerAdd 4.0<Damage>
    }
    {
      Id = SourceGenerators
      Hotkey = 2
      Name = "Source Generators"
      Subtitle = "+6 DPS (compile-time boilerplate crush)"
      BaseCost = 25.0<Tokens>
      CostGrowth = 1.5
      MaxLevel = 25<Level>
      Effect = GlobalDpsAdd 6.0<Damage / Seconds>
    }
    {
      Id = NativeAot
      Hotkey = 3
      Name = "NativeAOT"
      Subtitle = "x1.35 total DPS per tier"
      BaseCost = 75.0<Tokens>
      CostGrowth = 2.1
      MaxLevel = 10<Level>
      Effect = GlobalDpsMultiplier 1.35
    }
    {
      Id = RecruitCSharp
      Hotkey = 4
      Name = "Recruit C#"
      Subtitle = "Joins squad (+10 base DPS)"
      BaseCost = 40.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(CSharp, 10.0<Damage / Seconds>)
    }
    {
      Id = SpanZeroAlloc
      Hotkey = 5
      Name = "Span<T> Zero-Alloc"
      Subtitle = "-15% GC drain, +15 max Stamina"
      BaseCost = 60.0<Tokens>
      CostGrowth = 1.55
      MaxLevel = 15<Level>
      Effect = StaminaEfficiency(0.15, 15.0<Stamina>)
    }
    {
      Id = RecruitGSharp
      Hotkey = 6
      Name = "Recruit G#"
      Subtitle = "Joins squad (+22 base DPS)"
      BaseCost = 220.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(GSharp, 22.0<Damage / Seconds>)
    }
    {
      Id = RecruitMew
      Hotkey = 7
      Name = "Recruit Mew"
      Subtitle = "Joins squad (+48 base DPS)"
      BaseCost = 520.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(Mew, 48.0<Damage / Seconds>)
    }
    {
      Id = RecruitOly
      Hotkey = 8
      Name = "Recruit Oly"
      Subtitle = "Joins squad (+96 base DPS)"
      BaseCost = 1200.0<Tokens>
      CostGrowth = 1.0
      MaxLevel = 1<Level>
      Effect = RecruitHero(Oly, 96.0<Damage / Seconds>)
    }
  |]

  /// Campaign ladder: model-parody bosses lead up to ClosedAI, then Arc II
  /// climbs Couplet (Haiku), Ballad (Sonnet), Symphony (Opus) into the
  /// ultimate final villain: Misantropic - The Hypocrite Singularity.
  let stages: StageDef[] = [|
    {
      Index = 0<StageIdx>
      WorldNumber = 1
      Company = ClosedAI
      CompanyName = "ClosedAI"
      Title = "Stage 1: Free-Tier Waiting Room"
      BlockerName = "Quip-4o"
      ResourceName = "closedai_1_quip.kdl"
      BaseEnemyHp = 35.0<Damage>
      TokenReward = 12.0<Tokens>
      KillsToBreakthrough = 3
    }
    {
      Index = 1<StageIdx>
      WorldNumber = 2
      Company = ClosedAI
      CompanyName = "ClosedAI"
      Title = "Stage 2: Reasoning Spire"
      BlockerName = "Ruminate-o3"
      ResourceName = "closedai_2_ruminate.kdl"
      BaseEnemyHp = 110.0<Damage>
      TokenReward = 30.0<Tokens>
      KillsToBreakthrough = 4
    }
    {
      Index = 2<StageIdx>
      WorldNumber = 3
      Company = ClosedAI
      CompanyName = "ClosedAI"
      Title = "Stage 3: Privatized Boardroom"
      BlockerName = "Paywall Sovereign"
      ResourceName = "closedai_3_paywall.kdl"
      BaseEnemyHp = 340.0<Damage>
      TokenReward = 85.0<Tokens>
      KillsToBreakthrough = 4
    }
    {
      Index = 3<StageIdx>
      WorldNumber = 4
      Company = Misantropic
      CompanyName = "Misantropic"
      Title = "Stage 4: Verse Courtyard"
      BlockerName = "Couplet"
      ResourceName = "misantropic_4_couplet.kdl"
      BaseEnemyHp = 780.0<Damage>
      TokenReward = 180.0<Tokens>
      KillsToBreakthrough = 5
    }
    {
      Index = 4<StageIdx>
      WorldNumber = 5
      Company = Misantropic
      CompanyName = "Misantropic"
      Title = "Stage 5: Chamber of Ballads"
      BlockerName = "Ballad"
      ResourceName = "misantropic_5_ballad.kdl"
      BaseEnemyHp = 1850.0<Damage>
      TokenReward = 400.0<Tokens>
      KillsToBreakthrough = 5
    }
    {
      Index = 5<StageIdx>
      WorldNumber = 6
      Company = Misantropic
      CompanyName = "Misantropic"
      Title = "Stage 6: Grand Hall of Symphony"
      BlockerName = "Symphony"
      ResourceName = "misantropic_6_symphony.kdl"
      BaseEnemyHp = 4400.0<Damage>
      TokenReward = 920.0<Tokens>
      KillsToBreakthrough = 5
    }
    {
      Index = 6<StageIdx>
      WorldNumber = 7
      Company = Misantropic
      CompanyName = "Misantropic"
      Title = "Stage 7: The Hypocrite's Throne"
      BlockerName = "Hypocrite Singularity"
      ResourceName = "misantropic_7_throne.kdl"
      BaseEnemyHp = 12000.0<Damage>
      TokenReward = 2600.0<Tokens>
      KillsToBreakthrough = 6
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
