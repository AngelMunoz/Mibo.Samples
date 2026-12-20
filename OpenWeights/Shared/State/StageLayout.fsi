namespace OpenWeights.State

open Mibo.Markup

module StageLayout =

  val surface: Doc.Surface<StageTile>

  val buildFromKdl:
    stageTitle: string * kdlSource: string ->
      Result<ArenaLayout, StageLoadError>

  val loadStage: stage: StageDef -> Result<ArenaLayout, StageLoadError>
