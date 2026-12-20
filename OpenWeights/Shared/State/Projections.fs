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
}

[<Sealed>]
type Projections(economy: EconomyModel, combat: CombatModel) =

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

  member val CurrentStage: aval<StageDef> =
    combat.StageIndex |> AVal.map Catalog.stageAt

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

      5.0<Damage> + bonus)

  member val TotalDps: aval<float<Damage / Seconds>> =
    AVal.map2
      (fun
           (heroes: LanguageDef[])
           (levels: FrozenDictionary<UpgradeId, int<Level>>) ->
        let baseHeroDps = heroes |> Array.sumBy(fun h -> h.BaseDps)

        let flatUpgradeDps =
          Catalog.upgrades
          |> Array.sumBy(fun def ->
            let lvl = levelIn(def.Id, levels)

            match def.Effect with
            | GlobalDpsAdd bonus -> bonus * float(int lvl)
            | _ -> 0.0<Damage / Seconds>)

        let multiplier =
          Catalog.upgrades
          |> Array.fold
            (fun acc def ->
              let lvl = levelIn(def.Id, levels)

              match def.Effect with
              | GlobalDpsMultiplier factor when int lvl > 0 ->
                acc * (factor ** float(int lvl))
              | _ -> acc)
            1.0

        (baseHeroDps + flatUpgradeDps) * multiplier)
      activeHeroesVal
      levelsVal

  member val EnemyHpRatio: aval<float32> =
    AVal.map2
      (fun (hp: float<Damage>) (maxHp: float<Damage>) ->
        if maxHp <= 0.0<Damage> then
          0f
        else
          float32(max 0.0 (float hp / float maxHp)))
      combat.EnemyHp
      combat.EnemyMaxHp

  member val CanBreakthrough: aval<bool> =
    AVal.map2
      (fun broken stageIdx ->
        broken && (Catalog.nextStageIndex stageIdx).IsSome)
      combat.BarrierBroken
      combat.StageIndex

  member val UpgradeCards: aval<UpgradeCardSnapshot[]> =
    AVal.map2
      (fun
           (tokens: float<Tokens>)
           (levels: FrozenDictionary<UpgradeId, int<Level>>) ->
        Catalog.upgrades
        |> Array.map(fun def ->
          let lvl = levelIn(def.Id, levels)
          let isMaxed = lvl >= def.MaxLevel
          let nextCost = Economy.costFor(def, lvl)

          {
            Def = def
            Level = lvl
            NextCost = nextCost
            Affordable = (not isMaxed) && tokens >= nextCost
            IsMaxed = isMaxed
          }))
      economy.Tokens
      levelsVal
