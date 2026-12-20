namespace OpenWeights.State

open System
open System.Buffers
open System.IO
open System.Text
open System.Text.Json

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
  let SchemaVersion = 1

  let upgradeToKey(id: UpgradeId) : string =
    match id with
    | NativeAot -> "native_aot"
    | SpanZeroAlloc -> "span_zero_alloc"
    | ServerGcPgo -> "server_gc_pgo"
    | SimdVector -> "simd_vector"
    | RecruitCSharp -> "recruit_csharp"
    | RecruitGSharp -> "recruit_gsharp"
    | RecruitMew -> "recruit_mew"
    | RecruitOly -> "recruit_oly"
    | LetInline -> "let_inline"
    | ActivePatterns -> "active_patterns"
    | SourceGenerators -> "source_generators"
    | RoslynAnalyzers -> "roslyn_analyzers"
    | AdaptiveGraph -> "adaptive_graph"
    | MinimalistKernel -> "minimalist_kernel"
    | DirectIlEmit -> "direct_il_emit"

  let tryParseUpgradeKey(key: string) : UpgradeId voption =
    match key with
    | "native_aot" -> ValueSome NativeAot
    | "span_zero_alloc" -> ValueSome SpanZeroAlloc
    | "server_gc_pgo" -> ValueSome ServerGcPgo
    | "simd_vector" -> ValueSome SimdVector
    | "recruit_csharp" -> ValueSome RecruitCSharp
    | "recruit_gsharp" -> ValueSome RecruitGSharp
    | "recruit_mew" -> ValueSome RecruitMew
    | "recruit_oly" -> ValueSome RecruitOly
    | "let_inline" -> ValueSome LetInline
    | "active_patterns" -> ValueSome ActivePatterns
    | "source_generators" -> ValueSome SourceGenerators
    | "roslyn_analyzers" -> ValueSome RoslynAnalyzers
    | "adaptive_graph" -> ValueSome AdaptiveGraph
    | "minimalist_kernel" -> ValueSome MinimalistKernel
    | "direct_il_emit" -> ValueSome DirectIlEmit
    | _ -> ValueNone

  let languageToKey(id: LanguageId) : string =
    match id with
    | FSharp -> "fsharp"
    | CSharp -> "csharp"
    | GSharp -> "gsharp"
    | Mew -> "mew"
    | Oly -> "oly"

  let tryParseLanguageKey(key: string) : LanguageId voption =
    match key with
    | "fsharp" -> ValueSome FSharp
    | "csharp" -> ValueSome CSharp
    | "gsharp" -> ValueSome GSharp
    | "mew" -> ValueSome Mew
    | "oly" -> ValueSome Oly
    | _ -> ValueNone

  let defaultSavePath() : string =
    let baseDir =
      Environment.GetFolderPath Environment.SpecialFolder.LocalApplicationData

    Path.Combine(baseDir, "OpenWeights", "save_v1.json")

  let serialize(data: SaveData) : string =
    let buf = ArrayBufferWriter<byte>()
    let opts = JsonWriterOptions(Indented = true)
    use writer = new Utf8JsonWriter(buf, opts)
    writer.WriteStartObject()
    writer.WriteNumber("schemaVersion", SchemaVersion)
    writer.WriteNumber("tokens", float data.Tokens)
    writer.WriteNumber("totalTokensEarned", float data.TotalTokensEarned)
    writer.WriteNumber("stageIndex", int data.StageIndex)
    writer.WriteNumber("totalKills", data.TotalKills)
    writer.WriteNumber("rebootCount", data.RebootCount)
    writer.WriteNumber("openRsiCount", data.OpenRsiCount)
    writer.WriteNumber("openWeightShards", data.OpenWeightShards)

    writer.WritePropertyName "upgradeLevels"
    writer.WriteStartObject()

    for id, lvl in data.UpgradeLevels do
      writer.WriteNumber(upgradeToKey id, int lvl)

    writer.WriteEndObject()

    writer.WritePropertyName "unlockedLanguages"
    writer.WriteStartArray()

    for lang in data.UnlockedLanguages do
      writer.WriteStringValue(languageToKey lang)

    writer.WriteEndArray()
    writer.WriteEndObject()
    writer.Flush()
    Encoding.UTF8.GetString buf.WrittenSpan

  let readInt(root: JsonElement, name: string) : Result<int, LoadError> =
    let mutable prop = Unchecked.defaultof<JsonElement>

    if not(root.TryGetProperty(name, &prop)) then
      Error(CorruptField(name, "missing required property"))
    elif prop.ValueKind <> JsonValueKind.Number then
      Error(CorruptField(name, "expected integer"))
    else
      let mutable value = 0

      if prop.TryGetInt32(&value) then
        Ok value
      else
        Error(CorruptField(name, "integer out of range"))

  let readNonNegInt(root: JsonElement, name: string) : Result<int, LoadError> =
    readInt(root, name)
    |> Result.bind(fun v ->
      if v < 0 then
        Error(CorruptField(name, "must be non-negative"))
      else
        Ok v)

  let readNonNegFloat
    (root: JsonElement, name: string)
    : Result<float, LoadError> =
    let mutable prop = Unchecked.defaultof<JsonElement>

    if not(root.TryGetProperty(name, &prop)) then
      Error(CorruptField(name, "missing required property"))
    elif prop.ValueKind <> JsonValueKind.Number then
      Error(CorruptField(name, "expected number"))
    else
      let v = prop.GetDouble()

      if Double.IsNaN v || Double.IsInfinity v || v < 0.0 then
        Error(CorruptField(name, "must be finite and non-negative"))
      else
        Ok v

  let readUpgrades
    (root: JsonElement)
    : Result<(UpgradeId * int<Level>)[], LoadError> =
    let mutable prop = Unchecked.defaultof<JsonElement>

    if not(root.TryGetProperty("upgradeLevels", &prop)) then
      Ok [||]
    elif prop.ValueKind <> JsonValueKind.Object then
      Error(CorruptField("upgradeLevels", "expected object"))
    else
      let parsed = ResizeArray<UpgradeId * int<Level>>()
      let mutable err: LoadError voption = ValueNone

      for entry in prop.EnumerateObject() do
        if err.IsNone then
          match tryParseUpgradeKey entry.Name with
          | ValueNone ->
            err <-
              ValueSome(
                CorruptField("upgradeLevels", $"unknown upgrade '{entry.Name}'")
              )
          | ValueSome id ->
            let mutable lvl = 0

            if entry.Value.TryGetInt32(&lvl) && lvl >= 0 then
              parsed.Add(id, LanguagePrimitives.Int32WithMeasure<Level> lvl)
            else
              err <-
                ValueSome(
                  CorruptField(
                    "upgradeLevels",
                    $"invalid level for '{entry.Name}'"
                  )
                )

      match err with
      | ValueSome e -> Error e
      | ValueNone -> Ok(parsed.ToArray())

  let readLanguages(root: JsonElement) : Result<LanguageId[], LoadError> =
    let mutable prop = Unchecked.defaultof<JsonElement>

    if not(root.TryGetProperty("unlockedLanguages", &prop)) then
      Ok [| FSharp |]
    elif prop.ValueKind <> JsonValueKind.Array then
      Error(CorruptField("unlockedLanguages", "expected array"))
    else
      let parsed = ResizeArray<LanguageId>()
      let mutable err: LoadError voption = ValueNone

      for elem in prop.EnumerateArray() do
        if err.IsNone then
          if elem.ValueKind <> JsonValueKind.String then
            err <-
              ValueSome(CorruptField("unlockedLanguages", "expected string"))
          else
            match elem.GetString() with
            | null ->
              err <- ValueSome(CorruptField("unlockedLanguages", "null entry"))
            | s ->
              match tryParseLanguageKey s with
              | ValueNone ->
                err <-
                  ValueSome(
                    CorruptField("unlockedLanguages", $"unknown language '{s}'")
                  )
              | ValueSome lang ->
                if not(parsed.Contains lang) then
                  parsed.Add lang

      match err with
      | ValueSome e -> Error e
      | ValueNone ->
        if not(parsed.Contains FSharp) then
          parsed.Insert(0, FSharp)

        Ok(parsed.ToArray())

  [<Struct>]
  type SaveDraft = {
    Root: JsonElement
    Version: int
    Tokens: float<Tokens>
    TotalEarned: float<Tokens>
    StageIndex: int<StageIdx>
    TotalKills: int
    RebootCount: int
    OpenRsiCount: int
    OpenWeightShards: int
    UpgradeLevels: (UpgradeId * int<Level>)[]
    UnlockedLanguages: LanguageId[]
  }

  let inline readVersion(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readInt(draft.Root, "schemaVersion")
    |> Result.bind(fun version ->
      if version <> SchemaVersion then
        Error(UnsupportedVersion(version, SchemaVersion))
      else
        Ok { draft with Version = version })

  let inline readTokens(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegFloat(draft.Root, "tokens")
    |> Result.map(fun v -> { draft with Tokens = v * 1.0<Tokens> })

  let inline readTotalEarned(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegFloat(draft.Root, "totalTokensEarned")
    |> Result.map(fun v -> {
      draft with
          TotalEarned = v * 1.0<Tokens>
    })

  let inline readStageIndex(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegInt(draft.Root, "stageIndex")
    |> Result.bind(fun stageRaw ->
      if stageRaw >= Catalog.stages.Length then
        Error(
          CorruptField(
            "stageIndex",
            $"stage {stageRaw} out of range 0..{Catalog.stages.Length - 1}"
          )
        )
      else
        let idx = LanguagePrimitives.Int32WithMeasure<StageIdx> stageRaw
        Ok { draft with StageIndex = idx })

  let inline readTotalKills(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegInt(draft.Root, "totalKills")
    |> Result.map(fun v -> { draft with TotalKills = v })

  let inline readRebootCount(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegInt(draft.Root, "rebootCount")
    |> Result.map(fun v -> { draft with RebootCount = v })

  let inline readOpenRsiCount(draft: SaveDraft) : Result<SaveDraft, LoadError> =
    readNonNegInt(draft.Root, "openRsiCount")
    |> Result.map(fun v -> { draft with OpenRsiCount = v })

  let inline readOpenWeightShards
    (draft: SaveDraft)
    : Result<SaveDraft, LoadError> =
    readNonNegInt(draft.Root, "openWeightShards")
    |> Result.map(fun v -> { draft with OpenWeightShards = v })

  let inline readDraftUpgrades
    (draft: SaveDraft)
    : Result<SaveDraft, LoadError> =
    readUpgrades draft.Root
    |> Result.map(fun upgrades -> { draft with UpgradeLevels = upgrades })

  let inline readDraftLanguages
    (draft: SaveDraft)
    : Result<SaveDraft, LoadError> =
    readLanguages draft.Root
    |> Result.map(fun langs -> { draft with UnlockedLanguages = langs })

  let inline finishDraft(draft: SaveDraft) : SaveData = {
    SchemaVersion = draft.Version
    Tokens = draft.Tokens
    TotalTokensEarned = draft.TotalEarned
    StageIndex = draft.StageIndex
    TotalKills = draft.TotalKills
    RebootCount = draft.RebootCount
    OpenRsiCount = draft.OpenRsiCount
    OpenWeightShards = draft.OpenWeightShards
    UpgradeLevels = draft.UpgradeLevels
    UnlockedLanguages = draft.UnlockedLanguages
  }

  let deserialize(json: string) : Result<SaveData, LoadError> =
    let parsedDoc =
      try
        Ok(JsonDocument.Parse json)
      with ex ->
        Error(InvalidJson ex.Message)

    match parsedDoc with
    | Error err -> Error err
    | Ok doc ->
      use d = doc
      let root = d.RootElement

      if root.ValueKind <> JsonValueKind.Object then
        Error(InvalidJson "root JSON value must be an object")
      else
        Ok {
          Root = root
          Version = 0
          Tokens = 0.0<Tokens>
          TotalEarned = 0.0<Tokens>
          StageIndex = 0<StageIdx>
          TotalKills = 0
          RebootCount = 0
          OpenRsiCount = 0
          OpenWeightShards = 0
          UpgradeLevels = [||]
          UnlockedLanguages = [||]
        }
        |> Result.bind readVersion
        |> Result.bind readTokens
        |> Result.bind readTotalEarned
        |> Result.bind readStageIndex
        |> Result.bind readTotalKills
        |> Result.bind readRebootCount
        |> Result.bind readOpenRsiCount
        |> Result.bind readOpenWeightShards
        |> Result.bind readDraftUpgrades
        |> Result.bind readDraftLanguages
        |> Result.map finishDraft

  let saveToFile(path: string, data: SaveData) : Result<unit, SaveError> =
    try
      match Path.GetDirectoryName path with
      | null
      | "" -> ()
      | dir -> Directory.CreateDirectory dir |> ignore

      let json = serialize data
      let tmpPath = $"{path}.tmp"
      File.WriteAllText(tmpPath, json, Encoding.UTF8)
      File.Move(tmpPath, path, true)
      Ok()
    with ex ->
      Error(WriteFailed(path, ex.Message))

  let loadFromFile(path: string) : Result<SaveData, LoadError> =
    if not(File.Exists path) then
      Error(FileMissing path)
    else
      try
        let json = File.ReadAllText(path, Encoding.UTF8)
        deserialize json
      with ex ->
        Error(ReadFailed(path, ex.Message))

  let deleteFile(path: string) : unit =
    try
      if File.Exists path then
        File.Delete path
    with _ ->
      ()
