namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type SkillId =
  | PipelineOverdrive
  | GcCollect
  | RoslynStorm
  | ReactiveCascade
  | CrescentBarrage
  | DirectIlLance

[<Struct>]
type SkillSlotView = {
  Id: SkillId
  HotkeyLabel: string
  Name: string
  CooldownLeft: float32
  MaxCooldown: float32
  Unlocked: bool
  Ready: bool
}

[<Struct>]
type SkillWaveView = {
  Pos: Vector2
  MaxRadius: float32
  Progress: float32
  Rgb: struct (byte * byte * byte)
}

[<Struct>]
type SkillEffect =
  | BurstAreaDamage of
    origin: Vector2 *
    radius: float32 *
    dpsMultiplier: float *
    rgb: struct (byte * byte * byte) *
    banner: string
  | PurgeHazardsAndHeal of staminaFraction: float * origin: Vector2

[<Struct>]
type WaveSlot = {
  mutable Active: bool
  mutable Pos: Vector2
  mutable MaxRadius: float32
  mutable Age: float32
  mutable Duration: float32
  mutable Rgb: struct (byte * byte * byte)
}

[<Sealed>]
type SkillsModel() =
  let cooldowns = Array.create 6 0f
  let waves = Array.zeroCreate<WaveSlot> 8
  member val SlotsSnapshot = CVal.create<SkillSlotView[]> [||]
  member val WavesSnapshot = CVal.create<SkillWaveView[]> [||]
  member _.Cooldowns = cooldowns
  member _.Waves = waves

module Skills =

  let allSkills: SkillId[] = [|
    PipelineOverdrive
    GcCollect
    RoslynStorm
    ReactiveCascade
    CrescentBarrage
    DirectIlLance
  |]

  let slotIndex(id: SkillId) : int =
    match id with
    | PipelineOverdrive -> 0
    | GcCollect -> 1
    | RoslynStorm -> 2
    | ReactiveCascade -> 3
    | CrescentBarrage -> 4
    | DirectIlLance -> 5

  let hotkeyOf(id: SkillId) : string =
    match id with
    | PipelineOverdrive -> "Q"
    | GcCollect -> "E"
    | RoslynStorm -> "R"
    | ReactiveCascade -> "F"
    | CrescentBarrage -> "X"
    | DirectIlLance -> "C"

  let labelOf(id: SkillId) : string =
    match id with
    | PipelineOverdrive -> "Pipeline"
    | GcCollect -> "GC.Collect"
    | RoslynStorm -> "Roslyn"
    | ReactiveCascade -> "Cascade"
    | CrescentBarrage -> "Crescent"
    | DirectIlLance -> "IL Lance"

  let cooldownOf(id: SkillId) : float32 =
    match id with
    | PipelineOverdrive -> 20.0f
    | GcCollect -> 40.0f
    | RoslynStorm -> 28.0f
    | ReactiveCascade -> 32.0f
    | CrescentBarrage -> 26.0f
    | DirectIlLance -> 34.0f

  let rgbOf(id: SkillId) : struct (byte * byte * byte) =
    match id with
    | PipelineOverdrive -> struct (62uy, 218uy, 255uy)
    | GcCollect -> struct (88uy, 245uy, 186uy)
    | RoslynStorm -> struct (176uy, 118uy, 255uy)
    | ReactiveCascade -> struct (68uy, 240uy, 168uy)
    | CrescentBarrage -> struct (255uy, 132uy, 198uy)
    | DirectIlLance -> struct (255uy, 206uy, 72uy)

  let requiredHero(id: SkillId) : LanguageId voption =
    match id with
    | PipelineOverdrive
    | GcCollect -> ValueNone
    | RoslynStorm -> ValueSome CSharp
    | ReactiveCascade -> ValueSome GSharp
    | CrescentBarrage -> ValueSome Mew
    | DirectIlLance -> ValueSome Oly

  let isUnlocked(id: SkillId, activeHeroes: LanguageDef[]) : bool =
    match requiredHero id with
    | ValueNone -> true
    | ValueSome req -> activeHeroes |> Array.exists(fun h -> h.Id = req)

  let spawnWave
    (
      pos: Vector2,
      maxRadius: float32,
      rgb: struct (byte * byte * byte),
      model: SkillsModel
    ) : unit =
    let mutable idx = -1

    for i in 0 .. model.Waves.Length - 1 do
      if idx < 0 && not model.Waves[i].Active then
        idx <- i

    if idx < 0 then
      idx <- 0

    model.Waves[idx] <-
      {
        Active = true
        Pos = pos
        MaxRadius = maxRadius
        Age = 0f
        Duration = 0.55f
        Rgb = rgb
      }

  let publish(activeHeroes: LanguageDef[], model: SkillsModel) : unit =
    let slotArr = Array.zeroCreate<SkillSlotView> allSkills.Length

    for i in 0 .. allSkills.Length - 1 do
      let id = allSkills[i]
      let unlocked = isUnlocked(id, activeHeroes)
      let cd = model.Cooldowns[i]

      slotArr[i] <- {
        Id = id
        HotkeyLabel = hotkeyOf id
        Name = labelOf id
        CooldownLeft = cd
        MaxCooldown = cooldownOf id
        Unlocked = unlocked
        Ready = unlocked && cd <= 0.01f
      }

    let mutable liveW = 0

    for i in 0 .. model.Waves.Length - 1 do
      if model.Waves[i].Active then
        liveW <- liveW + 1

    let waveArr =
      if liveW = 0 then
        [||]
      else
        let arr = Array.zeroCreate<SkillWaveView> liveW
        let mutable w = 0

        for i in 0 .. model.Waves.Length - 1 do
          let s = model.Waves[i]

          if s.Active then
            arr[w] <- {
              Pos = s.Pos
              MaxRadius = s.MaxRadius
              Progress = Math.Clamp(s.Age / max 0.01f s.Duration, 0f, 1f)
              Rgb = s.Rgb
            }

            w <- w + 1

        arr

    model.SlotsSnapshot.Set slotArr
    model.WavesSnapshot.Set waveArr

  let init() : SkillsModel =
    let m = SkillsModel()
    publish([||], m)
    m

  let clear(model: SkillsModel) : unit =
    Array.fill model.Cooldowns 0 model.Cooldowns.Length 0f

    for i in 0 .. model.Waves.Length - 1 do
      model.Waves[i].Active <- false

    publish([||], model)

  let tryCast
    (
      id: SkillId,
      origin: Vector2,
      activeHeroes: LanguageDef[],
      model: SkillsModel
    ) : SkillEffect voption =
    let idx = slotIndex id

    if not(isUnlocked(id, activeHeroes)) || model.Cooldowns[idx] > 0.01f then
      ValueNone
    else
      model.Cooldowns[idx] <- cooldownOf id
      let rgb = rgbOf id

      let effect, radius =
        match id with
        | PipelineOverdrive ->
          BurstAreaDamage(origin, 7.5f, 5.0, rgb, "PIPELINE OVERDRIVE!"), 7.5f
        | GcCollect -> PurgeHazardsAndHeal(0.40, origin), 8.5f
        | RoslynStorm ->
          BurstAreaDamage(origin, 9.0f, 6.0, rgb, "ROSLYN STORM!"), 9.0f
        | ReactiveCascade ->
          BurstAreaDamage(origin, 11.0f, 6.5, rgb, "REACTIVE CASCADE!"), 11.0f
        | CrescentBarrage ->
          BurstAreaDamage(origin, 12.0f, 7.2, rgb, "CRESCENT BARRAGE!"), 12.0f
        | DirectIlLance ->
          BurstAreaDamage(origin, 13.5f, 8.5, rgb, "DIRECT-IL LANCE!"), 13.5f

      spawnWave(origin, radius, rgb, model)
      publish(activeHeroes, model)
      ValueSome effect

  let tick
    (dt: float32, activeHeroes: LanguageDef[], model: SkillsModel)
    : unit =
    let step = max 0f dt

    for i in 0 .. model.Cooldowns.Length - 1 do
      if model.Cooldowns[i] > 0f then
        model.Cooldowns[i] <- max 0f (model.Cooldowns[i] - step)

    for i in 0 .. model.Waves.Length - 1 do
      if model.Waves[i].Active then
        let mutable w = model.Waves[i]
        w.Age <- w.Age + step

        if w.Age >= w.Duration then
          w.Active <- false

        model.Waves[i] <- w

    publish(activeHeroes, model)
