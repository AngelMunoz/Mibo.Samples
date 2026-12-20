namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type ParticleBurstArgs = {
  Pos: Vector2
  Count: int
  Rgb: struct (byte * byte * byte)
  Speed: float32
  SizePx: float32
}

[<Struct>]
type FloatingTextSpawnArgs = {
  Pos: Vector2
  Text: string
  Rgb: struct (byte * byte * byte)
  StartHeightPx: float32
}

[<Struct>]
type ParticleSlot = {
  mutable Active: bool
  mutable Pos: Vector2
  mutable Vel: Vector2
  mutable HeightPx: float32
  mutable HeightVel: float32
  mutable SizePx: float32
  mutable Age: float32
  mutable MaxAge: float32
  mutable Rgb: struct (byte * byte * byte)
}

[<Struct>]
type FloatingTextSlot = {
  mutable Active: bool
  mutable Pos: Vector2
  mutable HeightPx: float32
  mutable Text: string
  mutable Age: float32
  mutable MaxAge: float32
  mutable Rgb: struct (byte * byte * byte)
}

[<Sealed>]
type EffectsModel() =
  let particles = Array.zeroCreate<ParticleSlot> 128
  let texts = Array.zeroCreate<FloatingTextSlot> 32
  let mutable pCursor = 0
  let mutable tCursor = 0
  let mutable rngSeed = 0x51A7u

  member val ParticlesSnapshot = CVal.create<ParticleView[]> [||] with get, set
  member val TextsSnapshot = CVal.create<FloatingTextView[]> [||] with get, set
  member _.Particles = particles
  member _.Texts = texts

  member _.NextParticleSlot() =
    let idx = pCursor
    pCursor <- (pCursor + 1) % particles.Length
    idx

  member _.NextTextSlot() =
    let idx = tCursor
    tCursor <- (tCursor + 1) % texts.Length
    idx

  member _.NextFloat() =
    rngSeed <- rngSeed * 1664525u + 1013904223u
    float32(rngSeed >>> 8) / float32 0x01000000

module Effects =

  let init() : EffectsModel = EffectsModel()

  let clear(model: EffectsModel) : unit =
    for i in 0 .. model.Particles.Length - 1 do
      model.Particles[i].Active <- false

    for i in 0 .. model.Texts.Length - 1 do
      model.Texts[i].Active <- false

    model.ParticlesSnapshot.Set [||]
    model.TextsSnapshot.Set [||]

  let spawnBurst(args: ParticleBurstArgs, model: EffectsModel) : unit =
    let count = max 1 (min 16 args.Count)

    for _ in 0 .. count - 1 do
      let angle = model.NextFloat() * MathF.PI * 2f
      let speed = args.Speed * (0.45f + 0.85f * model.NextFloat())
      let idx = model.NextParticleSlot()

      model.Particles[idx] <-
        {
          Active = true
          Pos = args.Pos
          Vel = Vector2(MathF.Cos angle * speed, MathF.Sin angle * speed)
          HeightPx = 14f + model.NextFloat() * 14f
          HeightVel = 45f + model.NextFloat() * 55f
          SizePx = args.SizePx * (0.75f + 0.5f * model.NextFloat())
          Age = 0f
          MaxAge = 0.28f + 0.24f * model.NextFloat()
          Rgb = args.Rgb
        }

  let spawnText(args: FloatingTextSpawnArgs, model: EffectsModel) : unit =
    let idx = model.NextTextSlot()
    let jitterX = (model.NextFloat() - 0.5f) * 0.45f
    let jitterY = (model.NextFloat() - 0.5f) * 0.45f

    model.Texts[idx] <-
      {
        Active = true
        Pos = args.Pos + Vector2(jitterX, jitterY)
        HeightPx = args.StartHeightPx
        Text = args.Text
        Age = 0f
        MaxAge = 0.85f
        Rgb = args.Rgb
      }

  let tick(dt: float32, model: EffectsModel) : unit =
    let step = max 0f dt
    let mutable liveP = 0

    for i in 0 .. model.Particles.Length - 1 do
      if model.Particles[i].Active then
        let mutable p = model.Particles[i]
        p.Age <- p.Age + step

        if p.Age >= p.MaxAge then
          p.Active <- false
        else
          p.Pos <- p.Pos + p.Vel * step
          p.Vel <- p.Vel * MathF.Max(0f, 1f - 3.2f * step)
          p.HeightPx <- max 2f (p.HeightPx + p.HeightVel * step)
          p.HeightVel <- p.HeightVel - 160f * step
          liveP <- liveP + 1

        model.Particles[i] <- p

    let pViews =
      if liveP = 0 then
        [||]
      else
        let arr = Array.zeroCreate<ParticleView> liveP
        let mutable w = 0

        for i in 0 .. model.Particles.Length - 1 do
          let p = model.Particles[i]

          if p.Active then
            arr[w] <- {
              Pos = p.Pos
              HeightPx = p.HeightPx
              SizePx = p.SizePx
              LifeRatio = Math.Clamp(1f - p.Age / max 0.01f p.MaxAge, 0f, 1f)
              Rgb = p.Rgb
            }

            w <- w + 1

        arr

    let mutable liveT = 0

    for i in 0 .. model.Texts.Length - 1 do
      if model.Texts[i].Active then
        let mutable t = model.Texts[i]
        t.Age <- t.Age + step

        if t.Age >= t.MaxAge then
          t.Active <- false
        else
          t.HeightPx <- t.HeightPx + 36f * step
          liveT <- liveT + 1

        model.Texts[i] <- t

    let tViews =
      if liveT = 0 then
        [||]
      else
        let arr = Array.zeroCreate<FloatingTextView> liveT
        let mutable w = 0

        for i in 0 .. model.Texts.Length - 1 do
          let t = model.Texts[i]

          if t.Active then
            arr[w] <- {
              Pos = t.Pos
              HeightPx = t.HeightPx
              Text = t.Text
              LifeRatio = Math.Clamp(1f - t.Age / max 0.01f t.MaxAge, 0f, 1f)
              Rgb = t.Rgb
            }

            w <- w + 1

        arr

    model.ParticlesSnapshot.Set pViews
    model.TextsSnapshot.Set tViews
