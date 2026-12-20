namespace OpenWeights.State

open System.Collections.Frozen
open Mibo.Adaptive
open OpenWeights.State.Systems

type UpgradeCardSnapshot = {
  Def: UpgradeDef
  Level: int<Level>
  NextCost: float<Tokens>
  Affordable: bool
  IsMaxed: bool
  IsLocked: bool
}

[<Sealed>]
type Projections
  (
    economy: EconomyModel,
    swarms: SwarmsModel,
    stamina: StaminaModel,
    prestige: PrestigeModel
  ) =

  let levelsVal: aval<FrozenDictionary<UpgradeId, int<Level>>> =
    AMap.toAVal economy.UpgradeLevels

  let unlockedVal: aval<FrozenDictionary<LanguageId, bool>> =
    AMap.toAVal economy.UnlockedLanguages

  let levelIn(id: UpgradeId, levels: FrozenDictionary<UpgradeId, int<Level>>) =
    match levels.TryGetValue id with
    | true, lvl -> lvl
    | false, _ -> 0<Level>

  let activeHeroesVal: aval<LanguageDef[]> =
    unlockedVal
    |> AVal.map(fun unlocked ->
      Catalog.languages
      |> Array.filter(fun lang ->
        match unlocked.TryGetValue lang.Id with
        | true, true -> true
        | _ -> false))

  let maxStaminaVal: aval<float<Stamina>> =
    AVal.map2
      (fun (levels: FrozenDictionary<UpgradeId, int<Level>>) (shards: int) ->
        let bonus =
          Catalog.upgrades
          |> Array.sumBy(fun def ->
            let lvl = levelIn(def.Id, levels)

            match def.Effect with
            | StaminaEfficiency(_, maxBonus) -> maxBonus * float(int lvl)
            | _ -> 0.0<Stamina>)

        Stamina.BaseMaxStamina * 1.0<Stamina>
        + bonus
        + Prestige.staminaBonusFor shards)
      levelsVal
      prestige.OpenWeightShards

  let upgradeCardsVal: aval<UpgradeCardSnapshot[]> =
    AVal.map3
      (fun
           (tokens: float<Tokens>)
           (levels: FrozenDictionary<UpgradeId, int<Level>>)
           (unlocked: FrozenDictionary<LanguageId, bool>) ->
        Catalog.upgrades
        |> Array.map(fun def ->
          let lvl = levelIn(def.Id, levels)
          let isMaxed = lvl >= def.MaxLevel
          let nextCost = Economy.costFor(def, lvl)

          let isLocked =
            match def.Scope with
            | GlobalUpgrade -> false
            | LanguageUpgrade owner ->
              match unlocked.TryGetValue owner with
              | true, true -> false
              | _ -> true

          {
            Def = def
            Level = lvl
            NextCost = nextCost
            Affordable = (not isMaxed) && (not isLocked) && tokens >= nextCost
            IsMaxed = isMaxed
            IsLocked = isLocked
          }))
      economy.Tokens
      levelsVal
      unlockedVal

  member val CurrentStage: aval<StageDef> =
    swarms.StageIndex |> AVal.map Catalog.stageAt

  member val ActiveHeroes: aval<LanguageDef[]> = activeHeroesVal

  member val ClickPower: aval<float<Damage>> =
    levelsVal
    |> AVal.map(fun levels ->
      let bonus =
        Catalog.upgrades
        |> Array.sumBy(fun def ->
          let lvl = levelIn(def.Id, levels)

          match def.Effect with
          | ClickPowerAdd dmg -> dmg * float(int lvl)
          | _ -> 0.0<Damage>)

      8.0<Damage> + bonus)

  member val TotalDps: aval<float<Damage / Seconds>> =
    AVal.map3
      (fun
           (heroes: LanguageDef[])
           (levels: FrozenDictionary<UpgradeId, int<Level>>)
           (shards: int) ->
        let baseHeroDps = heroes |> Array.sumBy(fun h -> h.BaseDps)

        let flatUpgradeDps =
          Catalog.upgrades
          |> Array.sumBy(fun def ->
            let lvl = levelIn(def.Id, levels)

            match def.Effect with
            | GlobalDpsAdd bonus -> bonus * float(int lvl)
            | _ -> 0.0<Damage / Seconds>)

        let upgradeMult =
          Catalog.upgrades
          |> Array.fold
            (fun acc def ->
              let lvl = levelIn(def.Id, levels)

              match def.Effect with
              | GlobalDpsMultiplier factor when int lvl > 0 ->
                acc * (factor ** float(int lvl))
              | _ -> acc)
            1.0

        let prestigeMult = Prestige.dpsMultiplierFor shards
        (baseHeroDps + flatUpgradeDps) * upgradeMult * prestigeMult)
      activeHeroesVal
      levelsVal
      prestige.OpenWeightShards

  member val TokenMultiplier: aval<float> =
    levelsVal
    |> AVal.map(fun levels ->
      Catalog.upgrades
      |> Array.fold
        (fun acc def ->
          let lvl = levelIn(def.Id, levels)

          match def.Effect with
          | TokenGainMultiplier bonus when int lvl > 0 ->
            acc + bonus * float(int lvl)
          | _ -> acc)
        1.0)

  member val MaxStamina: aval<float<Stamina>> = maxStaminaVal

  member val StaminaDrainMultiplier: aval<float> =
    levelsVal
    |> AVal.map(fun levels ->
      Catalog.upgrades
      |> Array.fold
        (fun acc def ->
          let lvl = levelIn(def.Id, levels)

          match def.Effect with
          | StaminaEfficiency(reduction, _) when int lvl > 0 ->
            acc * ((1.0 - reduction) ** float(int lvl))
          | GlobalDpsMultiplier _ when int lvl > 0 ->
            // NativeAOT trims runtime overhead slightly per tier
            acc * (0.94 ** float(int lvl))
          | _ -> acc)
        1.0
      |> max 0.15)

  member val StaminaRatio: aval<float32> =
    AVal.map2
      (fun (cur: float<Stamina>) (maxS: float<Stamina>) ->
        if maxS <= 0.0<Stamina> then
          0f
        else
          float32(max 0.0 (min 1.0 (float cur / float maxS))))
      stamina.Current
      maxStaminaVal

  member val BossHpRatio: aval<float32> =
    AVal.map2
      (fun (hp: float<Damage>) (maxHp: float<Damage>) ->
        if maxHp <= 0.0<Damage> then
          0f
        else
          float32(max 0.0 (min 1.0 (float hp / float maxHp))))
      swarms.CurrentBossHp
      swarms.CurrentBossMaxHp

  member val CanBreakthrough: aval<bool> =
    AVal.map2
      (fun cleared stageIdx ->
        cleared && (Catalog.nextStageIndex stageIdx).IsSome)
      swarms.StageCleared
      swarms.StageIndex

  member val CanPrestige: aval<bool> =
    AVal.map2
      (fun stageIdx cleared -> Prestige.canPrestige(stageIdx, cleared))
      swarms.StageIndex
      swarms.StageCleared

  member val PendingShards: aval<int> =
    economy.TotalTokensEarned |> AVal.map Prestige.computeShardGain

  member val OpenRsiCount: aval<int> = prestige.OpenRsiCount

  member val OpenWeightShards: aval<int> = prestige.OpenWeightShards

  member val UpgradeCards: aval<UpgradeCardSnapshot[]> = upgradeCardsVal

  member val GlobalCards: aval<UpgradeCardSnapshot[]> =
    upgradeCardsVal
    |> AVal.map(Array.filter(fun c -> c.Def.Scope = GlobalUpgrade))

  member val SquadCards: aval<UpgradeCardSnapshot[]> =
    upgradeCardsVal
    |> AVal.map(
      Array.filter(fun c ->
        match c.Def.Scope with
        | LanguageUpgrade _ -> true
        | GlobalUpgrade -> false)
    )
