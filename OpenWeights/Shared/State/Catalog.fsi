namespace OpenWeights.State

module Catalog =

  val languages: LanguageDef[]

  val upgrades: UpgradeDef[]

  val stages: StageDef[]

  val tryFindLanguage: id: LanguageId -> LanguageDef voption

  val tryFindUpgrade: id: UpgradeId -> UpgradeDef voption

  val tryUpgradeByHotkey: hotkey: int -> UpgradeId voption

  val stageAt: idx: int<StageIdx> -> StageDef

  val nextStageIndex: idx: int<StageIdx> -> int<StageIdx> voption
