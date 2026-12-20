namespace OpenWeights.State

type SaveData = {
  SchemaVersion: int
  Tokens: float<Tokens>
  TotalTokensEarned: float<Tokens>
  StageIndex: int<StageIdx>
  TotalKills: int
  RebootCount: int
  OpenRsiCount: int
  OpenWeightShards: int
  UpgradeLevels: (UpgradeId * int<Level>)[]
  UnlockedLanguages: LanguageId[]
}

type SaveError = WriteFailed of path: string * detail: string

type LoadError =
  | FileMissing of path: string
  | ReadFailed of path: string * detail: string
  | InvalidJson of detail: string
  | UnsupportedVersion of found: int * expected: int
  | CorruptField of field: string * detail: string

module Persistence =

  [<Literal>]
  val SchemaVersion: int = 1

  val defaultSavePath: unit -> string

  val serialize: data: SaveData -> string

  val deserialize: json: string -> Result<SaveData, LoadError>

  val saveToFile: path: string * data: SaveData -> Result<unit, SaveError>

  val loadFromFile: path: string -> Result<SaveData, LoadError>

  val deleteFile: path: string -> unit
