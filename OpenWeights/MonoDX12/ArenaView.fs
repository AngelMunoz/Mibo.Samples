namespace OpenWeights.MonoGameHost

open System
open System.Numerics
open Microsoft.Xna.Framework.Graphics
open Mibo
open Mibo.Elmish
open Mibo.Elmish.Graphics
open Mibo.Elmish.Graphics2D
open Mibo.Layout
open OpenWeights
open OpenWeights.State
open OpenWeights.State.Systems

module Layers =
  [<Literal>]
  let Backdrop = -20<RenderLayer>

  [<Literal>]
  let Floor = 0<RenderLayer>

  [<Literal>]
  let FloorLines = 2<RenderLayer>

  [<Literal>]
  let GroundMarker = 5<RenderLayer>

  [<Literal>]
  let Shadows = 8<RenderLayer>

  [<Literal>]
  let EntitiesBase = 10<RenderLayer>

  [<Literal>]
  let Projectiles = 900<RenderLayer>

  [<Literal>]
  let UiPanel = 1000<RenderLayer>

  [<Literal>]
  let Labels = 2000<RenderLayer>

module ArenaView =

  let fontPath = "Fonts/Monogram"
  let viewportCenter = Application.ArenaViewportCenter
  let hw = IsoMath.TileHalfWidth
  let hh = IsoMath.TileHalfHeight

  [<Struct>]
  type IsoDiamond = {
    Top: Vector2
    Left: Vector2
    Bottom: Vector2
    Right: Vector2
  }

  [<Struct>]
  type QuadArgs = {
    A: Vector2
    B: Vector2
    C: Vector2
    D: Vector2
    Color: Mibo.Color
    Layer: int<RenderLayer>
  }

  [<Struct>]
  type DiamondOutlineArgs = {
    Center: Vector2
    Scale: float32
    Color: Mibo.Color
    Layer: int<RenderLayer>
  }

  [<Struct>]
  type IsoPrismArgs = {
    WorldPos: Vector2
    CamPos: Vector2
    HeightPx: float32
    TopColor: Mibo.Color
  }

  [<Struct>]
  type SpriteDrawArgs = {
    Texture: Texture2D
    FeetPos: Vector2
    WidthPx: float32
    HeightPx: float32
    FrameIndex: int
    FrameCount: int
    RowIndex: int
    RowCount: int
    FlipX: bool
    Tint: Mibo.Color
    Layer: int<RenderLayer>
  }

  [<Struct>]
  type HeroDrawArgs = {
    Hero: LanguageDef
    Index: int
    Frame: Frame.RenderFrame
    Assets: IAssets
    Font: SpriteFont
  }

  [<Struct>]
  type EnemyDrawArgs = {
    Enemy: EnemyView
    Frame: Frame.RenderFrame
    Assets: IAssets
    Font: SpriteFont
  }

  let heroAnimTexturePath(lang: LanguageId) : string =
    match lang with
    | FSharp -> "openweights/characters/fsharp_8dir"
    | CSharp -> "openweights/characters/csharp_8dir"
    | GSharp -> "openweights/characters/gsharp_8dir"
    | Mew -> "openweights/characters/mew_8dir"
    | Oly -> "openweights/characters/oly_8dir"

  let octantRowAndFlip(aimDir: Vector2) : struct (int * bool) =
    let angle = MathF.Atan2(aimDir.Y, aimDir.X)
    let sector = (int(MathF.Round(angle / (MathF.PI / 4f))) + 8) % 8

    match sector with
    | 0 -> struct (2, false)
    | 1 -> struct (1, false)
    | 2 -> struct (0, false)
    | 3 -> struct (1, true)
    | 4 -> struct (2, true)
    | 5 -> struct (3, true)
    | 6 -> struct (4, false)
    | _ -> struct (3, false)

  let skyboxTexturePath(company: CompanyId) : string =
    match company with
    | ClosedAI -> "openweights/skyboxes/sky_closedai"
    | Misantropic -> "openweights/skyboxes/sky_misantropic"

  let enemyTexturePath(stage: StageDef, kind: EnemyKind) : string =
    match stage.Company, kind with
    | ClosedAI, SwarmChaser -> "openweights/enemies/closedai_chaser"
    | ClosedAI, SwarmShield -> "openweights/enemies/closedai_shield"
    | Misantropic, SwarmChaser -> "openweights/enemies/misantropic_chaser"
    | Misantropic, SwarmShield -> "openweights/enemies/misantropic_shield"
    | _, StageBoss ->
      match stage.BossId with
      | CoupletBoss -> "openweights/enemies/boss_couplet"
      | Quip4oBoss -> "openweights/enemies/boss_quip"
      | BalladBoss -> "openweights/enemies/boss_ballad"
      | RuminateO3Boss -> "openweights/enemies/boss_ruminate"
      | SymphonyBoss -> "openweights/enemies/boss_symphony"
      | PaywallSovereignBoss -> "openweights/enemies/boss_closedai"
      | HypocriteSingularityBoss -> "openweights/enemies/boss_misantropic"

  let fillQuad(args: QuadArgs, buffer: RenderBuffer2D) : unit =
    buffer
      .triangle(args.A, args.B, args.C, args.Color, layer = args.Layer)
      .triangle(args.A, args.C, args.D, args.Color, layer = args.Layer)
      .drop()

  let drawSpriteBottomCentered
    (args: SpriteDrawArgs, buffer: RenderBuffer2D)
    : unit =
    let tex = args.Texture
    let frameCount = max 1 args.FrameCount
    let rowCount = max 1 args.RowCount
    let frameW = tex.Width / frameCount
    let frameH = tex.Height / rowCount
    let srcX = args.FrameIndex * frameW
    let srcY = args.RowIndex * frameH
    let srcW = if args.FlipX then -frameW else frameW

    let src = Microsoft.Xna.Framework.Rectangle(srcX, srcY, srcW, frameH)

    let dest =
      Microsoft.Xna.Framework.Rectangle(
        int(args.FeetPos.X - args.WidthPx * 0.5f),
        int(args.FeetPos.Y - args.HeightPx),
        int args.WidthPx,
        int args.HeightPx
      )

    let mgTint =
      Microsoft.Xna.Framework.Color(
        int args.Tint.R,
        int args.Tint.G,
        int args.Tint.B,
        int args.Tint.A
      )

    buffer
      .sprite(
        SpriteState.create(tex, dest, src)
        |> SpriteState.withColor mgTint
        |> SpriteState.withLayer args.Layer
      )
      .drop()

  let diamondAt(center: Vector2) : IsoDiamond = {
    Top = Vector2(center.X, center.Y - hh)
    Left = Vector2(center.X - hw, center.Y)
    Bottom = Vector2(center.X, center.Y + hh)
    Right = Vector2(center.X + hw, center.Y)
  }

  let langColor(lang: LanguageId) : Mibo.Color =
    match lang with
    | FSharp -> Mibo.Color.rgb 55uy 185uy 255uy
    | CSharp -> Mibo.Color.rgb 158uy 105uy 245uy
    | GSharp -> Mibo.Color.rgb 62uy 232uy 168uy
    | Mew -> Mibo.Color.rgb 248uy 148uy 198uy
    | Oly -> Mibo.Color.rgb 250uy 198uy 74uy

  let tileColor(company: CompanyId, tile: StageTile) : Mibo.Color =
    match company, tile with
    | ClosedAI, Floor -> Mibo.Color.rgb 34uy 40uy 56uy
    | ClosedAI, PatternFloor -> Mibo.Color.rgb 42uy 50uy 70uy
    | ClosedAI, Conduit -> Mibo.Color.rgb 40uy 92uy 122uy
    | ClosedAI, HeroPad -> Mibo.Color.rgb 48uy 92uy 148uy
    | ClosedAI, EdgeGate -> Mibo.Color.rgb 168uy 52uy 78uy
    | ClosedAI, Pillar -> Mibo.Color.rgb 112uy 126uy 156uy
    | ClosedAI, BossGate -> Mibo.Color.rgb 128uy 44uy 66uy
    | ClosedAI, BarrierStrip -> Mibo.Color.rgb 148uy 54uy 68uy
    | Misantropic, Floor -> Mibo.Color.rgb 66uy 54uy 52uy
    | Misantropic, PatternFloor -> Mibo.Color.rgb 86uy 68uy 62uy
    | Misantropic, Conduit -> Mibo.Color.rgb 156uy 68uy 58uy
    | Misantropic, HeroPad -> Mibo.Color.rgb 106uy 88uy 68uy
    | Misantropic, EdgeGate -> Mibo.Color.rgb 186uy 62uy 58uy
    | Misantropic, Pillar -> Mibo.Color.rgb 176uy 152uy 124uy
    | Misantropic, BossGate -> Mibo.Color.rgb 142uy 36uy 48uy
    | Misantropic, BarrierStrip -> Mibo.Color.rgb 196uy 128uy 52uy

  let bgColor(company: CompanyId) : Mibo.Color =
    match company with
    | ClosedAI -> Mibo.Color.rgb 14uy 18uy 28uy
    | Misantropic -> Mibo.Color.rgb 24uy 16uy 18uy

  let scaleColor(c: Mibo.Color, factor: float32) : Mibo.Color =
    let r = byte(Math.Clamp(float32 c.R * factor, 0f, 255f))
    let g = byte(Math.Clamp(float32 c.G * factor, 0f, 255f))
    let b = byte(Math.Clamp(float32 c.B * factor, 0f, 255f))
    Mibo.Color.rgb r g b

  let depthLayer(worldPos: Vector2) : int<RenderLayer> =
    let raw = int(MathF.Round(IsoMath.depthOf worldPos * 8f))

    LanguagePrimitives.Int32WithMeasure<RenderLayer>(
      int Layers.EntitiesBase + Math.Clamp(raw, 0, 820)
    )

  let drawDiamondOutline
    (args: DiamondOutlineArgs, buffer: RenderBuffer2D)
    : unit =
    let sx = hw * args.Scale
    let sy = hh * args.Scale
    let top = Vector2(args.Center.X, args.Center.Y - sy)
    let left = Vector2(args.Center.X - sx, args.Center.Y)
    let bottom = Vector2(args.Center.X, args.Center.Y + sy)
    let right = Vector2(args.Center.X + sx, args.Center.Y)

    buffer
      .line(top, left, args.Color, layer = args.Layer)
      .line(left, bottom, args.Color, layer = args.Layer)
      .line(bottom, right, args.Color, layer = args.Layer)
      .line(right, top, args.Color, layer = args.Layer)
      .drop()

  let drawIsoPrism(args: IsoPrismArgs, buffer: RenderBuffer2D) : unit =
    let baseCenter =
      IsoMath.worldToScreen(args.WorldPos, args.CamPos, viewportCenter)

    let topCenter = Vector2(baseCenter.X, baseCenter.Y - args.HeightPx)
    let b = diamondAt baseCenter
    let t = diamondAt topCenter
    let layer = depthLayer args.WorldPos

    fillQuad(
      {
        A = b.Left
        B = b.Bottom
        C = t.Bottom
        D = t.Left
        Color = scaleColor(args.TopColor, 0.72f)
        Layer = layer
      },
      buffer
    )

    fillQuad(
      {
        A = b.Bottom
        B = b.Right
        C = t.Right
        D = t.Bottom
        Color = scaleColor(args.TopColor, 0.50f)
        Layer = layer
      },
      buffer
    )

    fillQuad(
      {
        A = t.Top
        B = t.Left
        C = t.Bottom
        D = t.Right
        Color = args.TopColor
        Layer = layer
      },
      buffer
    )

    drawDiamondOutline(
      {
        Center = topCenter
        Scale = 1.0f
        Color = scaleColor(args.TopColor, 1.25f)
        Layer = layer
      },
      buffer
    )

  let drawFloor(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    let company = frame.Stage.Company
    let grid = frame.Arena.Backdrop

    let bounds =
      IsoMath.visibleCellBounds(
        frame.CameraPos,
        viewportCenter,
        1280f,
        598f,
        grid.Width,
        grid.Height
      )

    let lineCol =
      match company with
      | ClosedAI -> Mibo.Color.rgb 24uy 30uy 44uy
      | Misantropic -> Mibo.Color.rgb 48uy 36uy 34uy

    for y in bounds.MinY .. bounds.MaxY do
      for x in bounds.MinX .. bounds.MaxX do
        let tile =
          match CellGrid2D.get x y grid with
          | ValueSome t -> t
          | ValueNone -> Floor

        let center =
          IsoMath.worldToScreen(
            Vector2(float32 x + 0.5f, float32 y + 0.5f),
            frame.CameraPos,
            viewportCenter
          )

        let d = diamondAt center
        let baseCol = tileColor(company, tile)
        let tileNoise = float32(((x * 73 + y * 137) &&& 7) - 3) * 0.015f

        let col =
          match tile with
          | Conduit ->
            let wave =
              0.92f
              + 0.22f * MathF.Sin(frame.Elapsed * 3.2f + float32(x + y) * 0.45f)

            scaleColor(baseCol, wave)
          | _ -> scaleColor(baseCol, 1.0f + tileNoise)

        fillQuad(
          {
            A = d.Top
            B = d.Left
            C = d.Bottom
            D = d.Right
            Color = col
            Layer = Layers.Floor
          },
          buffer
        )

        drawDiamondOutline(
          {
            Center = center
            Scale = 1.0f
            Color = lineCol
            Layer = Layers.FloorLines
          },
          buffer
        )

        match tile with
        | PatternFloor ->
          drawDiamondOutline(
            {
              Center = center
              Scale = 0.58f
              Color = scaleColor(col, 1.12f)
              Layer = Layers.FloorLines
            },
            buffer
          )
        | Conduit ->
          drawDiamondOutline(
            {
              Center = center
              Scale = 0.46f
              Color = scaleColor(col, 1.45f)
              Layer = Layers.FloorLines
            },
            buffer
          )
        | _ -> ()

  let drawArenaOverlays
    (frame: Frame.RenderFrame, buffer: RenderBuffer2D)
    : unit =
    let company = frame.Stage.Company
    let arena = frame.Arena.Arena

    let bounds =
      IsoMath.visibleCellBounds(
        frame.CameraPos,
        viewportCenter,
        1280f,
        598f,
        arena.Width,
        arena.Height
      )

    for y in bounds.MinY .. bounds.MaxY do
      for x in bounds.MinX .. bounds.MaxX do
        match CellGrid2D.get x y arena with
        | ValueSome HeroPad ->
          let center =
            IsoMath.worldToScreen(
              Vector2(float32 x + 0.5f, float32 y + 0.5f),
              frame.CameraPos,
              viewportCenter
            )

          let d = diamondAt center

          fillQuad(
            {
              A = d.Top
              B = d.Left
              C = d.Bottom
              D = d.Right
              Color = tileColor(company, HeroPad)
              Layer = Layers.Floor
            },
            buffer
          )
        | ValueSome BarrierStrip ->
          let worldPos = Vector2(float32 x + 0.5f, float32 y + 0.5f)

          drawIsoPrism(
            {
              WorldPos = worldPos
              CamPos = frame.CameraPos
              HeightPx = 16f
              TopColor = tileColor(company, BarrierStrip)
            },
            buffer
          )
        | ValueSome Pillar ->
          let worldPos = Vector2(float32 x + 0.5f, float32 y + 0.5f)

          drawIsoPrism(
            {
              WorldPos = worldPos
              CamPos = frame.CameraPos
              HeightPx = 38f
              TopColor = tileColor(company, Pillar)
            },
            buffer
          )
        | ValueSome EdgeGate ->
          let worldPos = Vector2(float32 x + 0.5f, float32 y + 0.5f)
          let pulse = 0.85f + 0.15f * MathF.Sin(frame.Elapsed * 4f)
          let gateCol = scaleColor(tileColor(company, EdgeGate), pulse)

          drawIsoPrism(
            {
              WorldPos = worldPos
              CamPos = frame.CameraPos
              HeightPx = 24f
              TopColor = gateCol
            },
            buffer
          )
        | _ -> ()

  let drawSkillWaves(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    for wave in frame.SkillWaves do
      let center =
        IsoMath.worldToScreen(wave.Pos, frame.CameraPos, viewportCenter)

      let struct (r, g, b) = wave.Rgb
      let radius = wave.MaxRadius * wave.Progress
      let alpha = byte(Math.Clamp((1f - wave.Progress) * 185f, 0f, 185f))
      let fillAlpha = byte(Math.Clamp((1f - wave.Progress) * 58f, 0f, 58f))

      buffer
        .fillEllipse(
          int center.X,
          int center.Y,
          radius * hw * 0.92f,
          radius * hh * 0.92f,
          { R = r; G = g; B = b; A = fillAlpha },
          layer = Layers.GroundMarker
        )
        .drop()

      drawDiamondOutline(
        {
          Center = center
          Scale = max 0.3f (radius * 0.92f)
          Color = { R = r; G = g; B = b; A = alpha }
          Layer = Layers.Projectiles
        },
        buffer
      )

  let drawHazards(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    for hz in frame.Hazards do
      if
        IsoMath.isPointVisible(
          hz.Pos,
          frame.CameraPos,
          viewportCenter,
          1280f,
          620f,
          140f
        )
      then
        let center =
          IsoMath.worldToScreen(hz.Pos, frame.CameraPos, viewportCenter)

        let struct (r, g, b) = Debuffs.rgbOf hz.Kind
        let rx = hz.Radius * hw * 0.92f
        let ry = hz.Radius * hh * 0.92f

        if hz.IsActive then
          let pulse = 0.72f + 0.28f * MathF.Sin(frame.Elapsed * 10f)
          let alpha = byte(Math.Clamp(82f * pulse, 28f, 110f))

          buffer
            .fillEllipse(
              int center.X,
              int center.Y,
              rx,
              ry,
              { R = r; G = g; B = b; A = alpha },
              layer = Layers.GroundMarker
            )
            .drop()

          drawDiamondOutline(
            {
              Center = center
              Scale = hz.Radius * 0.9f
              Color = { R = r; G = g; B = b; A = 215uy }
              Layer = Layers.GroundMarker
            },
            buffer
          )
        else
          let fillAlpha = byte(Math.Clamp(22f + hz.Progress * 46f, 18f, 72f))

          buffer
            .fillEllipse(
              int center.X,
              int center.Y,
              rx * hz.Progress,
              ry * hz.Progress,
              { R = r; G = g; B = b; A = fillAlpha },
              layer = Layers.GroundMarker
            )
            .drop()

          drawDiamondOutline(
            {
              Center = center
              Scale = hz.Radius * 0.9f
              Color = { R = r; G = g; B = b; A = 165uy }
              Layer = Layers.GroundMarker
            },
            buffer
          )

  let skyPalette(stage: StageDef) : Mibo.Color * Mibo.Color * Mibo.Color =
    match stage.BossId with
    | CoupletBoss ->
      Mibo.Color.rgb 24uy 18uy 28uy,
      Mibo.Color.rgb 58uy 36uy 44uy,
      Mibo.Color.rgb 235uy 178uy 96uy
    | Quip4oBoss ->
      Mibo.Color.rgb 10uy 18uy 36uy,
      Mibo.Color.rgb 24uy 54uy 84uy,
      Mibo.Color.rgb 96uy 212uy 255uy
    | BalladBoss ->
      Mibo.Color.rgb 28uy 16uy 26uy,
      Mibo.Color.rgb 78uy 34uy 48uy,
      Mibo.Color.rgb 245uy 148uy 88uy
    | RuminateO3Boss ->
      Mibo.Color.rgb 12uy 12uy 34uy,
      Mibo.Color.rgb 42uy 30uy 82uy,
      Mibo.Color.rgb 164uy 118uy 255uy
    | SymphonyBoss ->
      Mibo.Color.rgb 32uy 10uy 18uy,
      Mibo.Color.rgb 92uy 24uy 38uy,
      Mibo.Color.rgb 255uy 110uy 92uy
    | PaywallSovereignBoss ->
      Mibo.Color.rgb 8uy 14uy 24uy,
      Mibo.Color.rgb 20uy 42uy 62uy,
      Mibo.Color.rgb 72uy 235uy 220uy
    | HypocriteSingularityBoss ->
      Mibo.Color.rgb 22uy 6uy 16uy,
      Mibo.Color.rgb 86uy 14uy 32uy,
      Mibo.Color.rgb 255uy 68uy 108uy

  let drawSkybox
    (frame: Frame.RenderFrame, assets: IAssets, buffer: RenderBuffer2D)
    : unit =
    let topCol, midCol, glowCol = skyPalette frame.Stage
    let skyTex = assets.Texture(skyboxTexturePath frame.Stage.Company)
    let relX = frame.CameraPos.X - float32 frame.Arena.Width * 0.5f
    let relY = frame.CameraPos.Y - float32 frame.Arena.Height * 0.5f
    let panX = Math.Clamp(relX * 2.8f, -68f, 68f)
    let panY = Math.Clamp(relY * 1.4f, -20f, 20f)
    let skyLayer = Layers.Backdrop - 2<RenderLayer>
    let washLayer = Layers.Backdrop - 1<RenderLayer>

    let skySrc =
      Microsoft.Xna.Framework.Rectangle(0, 0, skyTex.Width, skyTex.Height)

    let skyDest =
      Microsoft.Xna.Framework.Rectangle(
        int(-80f - panX),
        int(-20f - panY),
        1440,
        810
      )

    let skyTint =
      match frame.Stage.Company with
      | ClosedAI -> Microsoft.Xna.Framework.Color(200, 212, 232, 255)
      | Misantropic -> Microsoft.Xna.Framework.Color(220, 200, 198, 255)

    buffer
      .sprite(
        SpriteState.create(skyTex, skyDest, skySrc)
        |> SpriteState.withColor skyTint
        |> SpriteState.withLayer skyLayer
      )
      .drop()

    let washAlpha = byte(Math.Clamp(64 + frame.Stage.Tier * 11, 64, 118))

    buffer
      .fillRect(
        0f,
        0f,
        1280f,
        800f,
        {
          R = topCol.R
          G = topCol.G
          B = topCol.B
          A = washAlpha
        },
        layer = washLayer
      )
      .drop()

    let pulse =
      0.6f
      + 0.4f
        * MathF.Sin(frame.Elapsed * (0.45f + float32 frame.Stage.Tier * 0.15f))

    let glowAlpha =
      byte(Math.Clamp((8f + float32 frame.Stage.Tier * 5f) * pulse, 6f, 34f))

    buffer
      .fillRect(
        0f,
        0f,
        1280f,
        594f,
        {
          R = glowCol.R
          G = glowCol.G
          B = glowCol.B
          A = glowAlpha
        },
        layer = Layers.Backdrop
      )
      .drop()

  let drawAmbientMotes
    (frame: Frame.RenderFrame, buffer: RenderBuffer2D)
    : unit =
    let _, _, glowCol = skyPalette frame.Stage
    let r = glowCol.R
    let g = glowCol.G
    let b = glowCol.B
    let stageIdx = int frame.Stage.Index
    let moteCount = Math.Clamp(22 + stageIdx * 12, 22, 96)
    let speedBoost = 1f + float32 stageIdx * 0.28f
    let sizeBoost = 1f + float32 stageIdx * 0.16f
    let camOffX = frame.CameraPos.X * 16f
    let camOffY = frame.CameraPos.Y * 8f

    for i in 0 .. moteCount - 1 do
      let seedX = float32((i * 197 + 41) % 1280)
      let seedY = float32((i * 131 + 19) % 520)
      let swayX = MathF.Sin(frame.Elapsed * 0.8f + float32 i * 0.7f) * 18f

      let rawX =
        (seedX - camOffX
         + frame.Elapsed * float32(6 + i % 6) * speedBoost
         + swayX)
          %
          1280f

      let px = if rawX < 0f then rawX + 1280f else rawX

      // Later stages drift upward faster like ominous embers/ash.
      let rise = frame.Elapsed * float32(8 + i % 10) * speedBoost
      let rawY = (seedY - camOffY - rise) % 520f
      let py = 66f + (if rawY < 0f then rawY + 520f else rawY)

      let pulse =
        abs(
          MathF.Sin(frame.Elapsed * (1.3f + float32(i % 4) * 0.35f) + float32 i)
        )

      let baseAlpha = 34f + float32 stageIdx * 12f

      let alpha =
        byte(
          Math.Clamp(
            baseAlpha + (44f + float32 stageIdx * 8f) * pulse,
            24f,
            200f
          )
        )

      let radius = (1.8f + float32(i % 3) * 0.65f) * sizeBoost

      buffer
        .fillEllipse(
          int px,
          int py,
          radius,
          radius,
          { R = r; G = g; B = b; A = alpha },
          layer = Layers.Projectiles
        )
        .drop()

  let drawParticles(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    for p in frame.Particles do
      if
        IsoMath.isPointVisible(
          p.Pos,
          frame.CameraPos,
          viewportCenter,
          1280f,
          620f,
          40f
        )
      then
        let ground =
          IsoMath.worldToScreen(p.Pos, frame.CameraPos, viewportCenter)

        let struct (r, g, b) = p.Rgb
        let alpha = byte(Math.Clamp(p.LifeRatio * 255f, 0f, 255f))
        let sz = max 1.5f (p.SizePx * p.LifeRatio)

        buffer
          .fillEllipse(
            int ground.X,
            int(ground.Y - p.HeightPx),
            sz,
            sz,
            { R = r; G = g; B = b; A = alpha },
            layer = Layers.Projectiles
          )
          .drop()

  let drawFloatingTexts
    (frame: Frame.RenderFrame, font: SpriteFont, buffer: RenderBuffer2D)
    : unit =
    for t in frame.FloatingTexts do
      let ground = IsoMath.worldToScreen(t.Pos, frame.CameraPos, viewportCenter)
      let struct (r, g, b) = t.Rgb
      let alpha = byte(Math.Clamp(t.LifeRatio * 255f, 0f, 255f))

      let pos =
        Vector2(MathF.Round(ground.X - 28f), MathF.Round(ground.Y - t.HeightPx))

      buffer
        .text(
          font,
          t.Text,
          Vector2(pos.X + 1f, pos.Y + 1f),
          0.95f,
          tint = {
            R = 8uy
            G = 10uy
            B = 18uy
            A = alpha
          },
          layer = Layers.Labels
        )
        .text(
          font,
          t.Text,
          pos,
          0.95f,
          tint = { R = r; G = g; B = b; A = alpha },
          layer = Layers.Labels
        )
        .drop()

  let drawMoveTarget(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    match frame.MoveTarget with
    | ValueNone -> ()
    | ValueSome target ->
      let center =
        IsoMath.worldToScreen(target, frame.CameraPos, viewportCenter)

      let pulse = 0.55f + 0.18f * MathF.Sin(frame.Elapsed * 8f)

      drawDiamondOutline(
        {
          Center = center
          Scale = pulse
          Color = Mibo.Color.rgb 100uy 230uy 255uy
          Layer = Layers.GroundMarker
        },
        buffer
      )

      drawDiamondOutline(
        {
          Center = center
          Scale = pulse * 0.6f
          Color = Mibo.Color.rgb 200uy 250uy 255uy
          Layer = Layers.GroundMarker
        },
        buffer
      )

  let drawTokenShards(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    for shard in frame.TokenShards do
      if
        IsoMath.isPointVisible(
          shard.Pos,
          frame.CameraPos,
          viewportCenter,
          1280f,
          620f,
          40f
        )
      then
        let ground =
          IsoMath.worldToScreen(shard.Pos, frame.CameraPos, viewportCenter)

        let hover = 4f + MathF.Sin(frame.Elapsed * 6f + shard.Age * 5f) * 3f
        let c = Vector2(ground.X, ground.Y - hover)

        buffer.fillEllipse(
          int ground.X,
          int ground.Y,
          7f,
          3.5f,
          { R = 0uy; G = 0uy; B = 0uy; A = 110uy },
          layer = Layers.Shadows
        )
        |> ignore

        fillQuad(
          {
            A = Vector2(c.X, c.Y - 9f)
            B = Vector2(c.X - 7f, c.Y)
            C = Vector2(c.X, c.Y + 9f)
            D = Vector2(c.X + 7f, c.Y)
            Color = Mibo.Color.rgb 250uy 216uy 88uy
            Layer = depthLayer shard.Pos
          },
          buffer
        )

  let formationOffsets: Vector2[] = Projectiles.formationOffsets

  let drawHero(args: HeroDrawArgs, buffer: RenderBuffer2D) : unit =
    let frame = args.Frame
    let hero = args.Hero
    let idx = args.Index
    let slot = Projectiles.slotOf hero.Id

    let aimDir =
      if slot >= 0 && slot < frame.HeroFacings.Length then
        frame.HeroFacings[slot]
      else
        Vector2(frame.PartyFacing, 0f)

    let attackPulse =
      if slot >= 0 && slot < frame.HeroAttackPulses.Length then
        frame.HeroAttackPulses[slot]
      else
        frame.AttackPulse

    let lungeVec = aimDir * (attackPulse * 8f)
    let struct (dirRow, flipX) = octantRowAndFlip aimDir
    let lowStamina = frame.StaminaRatio < 0.3f

    let offset = formationOffsets[idx % formationOffsets.Length]

    let arenaSize =
      Vector2(float32 frame.Arena.Width, float32 frame.Arena.Height)

    let worldPos =
      IsoMath.clampToArena(frame.PartyPos + offset, arenaSize, 0.75f)

    let ground =
      IsoMath.worldToScreen(worldPos, frame.CameraPos, viewportCenter)

    let bobSin = abs(MathF.Sin(frame.WalkPhase + float32 idx * 1.1f))

    let bob =
      if frame.IsMoving then
        bobSin * 3.5f
      else
        MathF.Sin(frame.Elapsed * 2.6f + float32 idx * 1.1f) * 1.5f

    let layer = depthLayer worldPos

    let stretch =
      1.0f
      + (if frame.IsMoving then bobSin * 0.028f else 0f)
      + (attackPulse * 0.045f)

    let squash = 1.0f / stretch
    let drawW = 88f * squash
    let drawH = 88f * stretch

    let frameIdx =
      if attackPulse > 0.35f then
        3
      elif frame.IsMoving then
        let step =
          int(MathF.Floor(frame.WalkPhase / 1.85f + float32 idx * 0.5f)) &&& 1

        if step = 0 then 1 else 2
      else
        0

    let tint =
      if lowStamina && int(frame.Elapsed * 8f) % 2 = 0 then
        Mibo.Color.rgb 255uy 145uy 145uy
      else
        Mibo.Color.rgb 255uy 255uy 255uy

    buffer.fillEllipse(
      int ground.X,
      int ground.Y,
      20f,
      9f,
      { R = 0uy; G = 0uy; B = 0uy; A = 135uy },
      layer = Layers.Shadows
    )
    |> ignore

    let tex = args.Assets.Texture(heroAnimTexturePath hero.Id)

    let feet =
      Vector2(ground.X + lungeVec.X, ground.Y - bob + 5f + lungeVec.Y * 0.45f)

    if attackPulse > 0.2f then
      let aura = langColor hero.Id

      drawDiamondOutline(
        {
          Center = ground
          Scale = 0.55f + (1f - attackPulse) * 0.65f
          Color = {
            R = aura.R
            G = aura.G
            B = aura.B
            A = byte(attackPulse * 180f)
          }
          Layer = Layers.GroundMarker
        },
        buffer
      )

    drawSpriteBottomCentered(
      {
        Texture = tex
        FeetPos = feet
        WidthPx = drawW
        HeightPx = drawH
        FrameIndex = frameIdx
        FrameCount = 4
        RowIndex = dirRow
        RowCount = 5
        FlipX = flipX
        Tint = tint
        Layer = layer
      },
      buffer
    )

    buffer
      .text(
        args.Font,
        hero.Name,
        Vector2(MathF.Round(feet.X - 8f), MathF.Round(feet.Y - 94f)),
        0.9f,
        tint = Mibo.Color.rgb 240uy 248uy 255uy,
        layer = layer
      )
      .drop()

  let drawEnemy(args: EnemyDrawArgs, buffer: RenderBuffer2D) : unit =
    let e = args.Enemy
    let frame = args.Frame

    let ground = IsoMath.worldToScreen(e.Pos, frame.CameraPos, viewportCenter)

    let layer = depthLayer e.Pos
    let bob = MathF.Sin(frame.Elapsed * 4.5f + float32 e.Id) * 3f
    let tex = args.Assets.Texture(enemyTexturePath(frame.Stage, e.Kind))

    let tint =
      if e.HitFlash > 0.1f then
        Mibo.Color.rgb 255uy 120uy 120uy
      else
        Mibo.Color.rgb 255uy 255uy 255uy

    let sizePx, shadowRx, shadowAlpha, labelOffset =
      match e.Kind with
      | StageBoss ->
        let sz =
          match frame.Stage.BossId with
          | CoupletBoss -> 118f
          | Quip4oBoss -> 124f
          | BalladBoss -> 136f
          | RuminateO3Boss -> 140f
          | SymphonyBoss -> 150f
          | PaywallSovereignBoss -> 158f
          | HypocriteSingularityBoss -> 166f

        sz, 44f, 150uy, sz + 14f
      | SwarmShield -> 68f, 20f, 120uy, 72f
      | SwarmChaser -> 56f, 16f, 115uy, 60f

    buffer.fillEllipse(
      int ground.X,
      int ground.Y,
      shadowRx,
      shadowRx * 0.46f,
      {
        R = 0uy
        G = 0uy
        B = 0uy
        A = shadowAlpha
      },
      layer = Layers.Shadows
    )
    |> ignore

    if e.Kind = StageBoss then
      let ringColor =
        match frame.Stage.Company with
        | ClosedAI -> Mibo.Color.rgb 225uy 58uy 92uy
        | Misantropic -> Mibo.Color.rgb 215uy 112uy 54uy

      drawDiamondOutline(
        {
          Center = ground
          Scale = 1.55f + 0.1f * MathF.Sin(frame.Elapsed * 4.5f)
          Color = ringColor
          Layer = Layers.GroundMarker
        },
        buffer
      )

    let feet = Vector2(ground.X, ground.Y + 4f + bob)
    let breathe = 1.0f + MathF.Sin(frame.Elapsed * 3.8f + float32 e.Id) * 0.03f
    let hitSquash = if e.HitFlash > 0.1f then 1.09f else 1.0f
    let drawW = sizePx * hitSquash * (1.0f / breathe)
    let drawH = sizePx * breathe / hitSquash

    drawSpriteBottomCentered(
      {
        Texture = tex
        FeetPos = feet
        WidthPx = drawW
        HeightPx = drawH
        FrameIndex = 0
        FrameCount = 1
        RowIndex = 0
        RowCount = 1
        FlipX = e.Facing > 0f
        Tint = tint
        Layer = layer
      },
      buffer
    )

    if e.Kind = StageBoss then
      buffer
        .text(
          args.Font,
          frame.Stage.BlockerName,
          Vector2(
            MathF.Round(ground.X - 36f),
            MathF.Round(feet.Y - labelOffset)
          ),
          0.95f,
          tint = Mibo.Color.rgb 255uy 236uy 220uy,
          layer = layer
        )
        .drop()
    elif e.HpRatio < 0.99f then
      let bw = 34f
      let bx = ground.X - bw * 0.5f
      let by = feet.Y - labelOffset

      buffer
        .fillRect(bx, by, bw, 4f, Mibo.Color.rgb 28uy 16uy 22uy, layer = layer)
        .fillRect(
          bx,
          by,
          bw * e.HpRatio,
          4f,
          Mibo.Color.rgb 240uy 82uy 104uy,
          layer = layer
        )
        .drop()

  let drawProjectilesAndBeams
    (frame: Frame.RenderFrame, buffer: RenderBuffer2D)
    : unit =
    for b in frame.Beams do
      let a = IsoMath.worldToScreen(b.FromPos, frame.CameraPos, viewportCenter)
      let c = IsoMath.worldToScreen(b.ToPos, frame.CameraPos, viewportCenter)
      let col = scaleColor(langColor b.Lang, 0.7f + 0.5f * b.LifeRatio)

      buffer.lineThick(
        Vector2(a.X, a.Y - 32f),
        Vector2(c.X, c.Y - 22f),
        col,
        thickness = 2.8f * b.LifeRatio + 1.2f,
        layer = Layers.Projectiles
      )
      |> ignore

    for p in frame.Projectiles do
      let g = IsoMath.worldToScreen(p.Pos, frame.CameraPos, viewportCenter)
      let pt = Vector2(g.X, g.Y - 26f)
      let col = langColor p.Lang
      let sDir = Vector2(p.Dir.X - p.Dir.Y, (p.Dir.X + p.Dir.Y) * 0.5f)

      let norm =
        if sDir.LengthSquared() > 0.0001f then
          Vector2.Normalize sDir
        else
          Vector2(1f, 0f)

      let tail = pt - norm * 16f

      match p.Lang with
      | FSharp ->
        buffer
          .lineThick(
            tail,
            pt,
            col,
            thickness = 3.5f,
            layer = Layers.Projectiles
          )
          .fillEllipse(
            int pt.X,
            int pt.Y,
            5f,
            5f,
            Mibo.Color.rgb 220uy 250uy 255uy,
            layer = Layers.Projectiles
          )
          .drop()
      | CSharp ->
        fillQuad(
          {
            A = Vector2(pt.X, pt.Y - 8f)
            B = Vector2(pt.X - 7f, pt.Y)
            C = Vector2(pt.X, pt.Y + 8f)
            D = Vector2(pt.X + 7f, pt.Y)
            Color = col
            Layer = Layers.Projectiles
          },
          buffer
        )
      | Oly ->
        buffer.lineThick(
          pt - norm * 26f,
          pt + norm * 8f,
          col,
          thickness = 4.5f,
          layer = Layers.Projectiles
        )
        |> ignore
      | Mew
      | GSharp ->
        buffer.fillEllipse(
          int pt.X,
          int pt.Y,
          5.5f,
          4.5f,
          col,
          layer = Layers.Projectiles
        )
        |> ignore

  let drawHud
    (frame: Frame.RenderFrame, font: SpriteFont, buffer: RenderBuffer2D)
    : unit =
    let progressText =
      if frame.BossAlive then
        "BOSS ACTIVE"
      elif frame.StageCleared then
        "STAGE CLEAR"
      else
        let shown = min frame.KillsInStage frame.Stage.KillsToBreakthrough
        $"Clears: {shown}/{frame.Stage.KillsToBreakthrough}"

    let prestigeSuffix =
      if frame.OpenWeightShards > 0 then
        $" | S:{frame.OpenWeightShards}"
      else
        ""

    let muteSuffix = if frame.AudioMuted then " | MUTED" else ""

    buffer
      .fillRect(
        0f,
        0f,
        1280f,
        66f,
        Mibo.Color.rgb 14uy 17uy 26uy,
        layer = Layers.UiPanel
      )
      .text(
        font,
        $"OPENWEIGHTS - {frame.Stage.CompanyName} | {frame.Stage.Title}{muteSuffix}",
        Vector2(20f, 10f),
        1.0f,
        tint = Mibo.Color.rgb 120uy 210uy 255uy,
        layer = Layers.Labels
      )
      .text(
        font,
        $"Tok:{int frame.Tokens} | DPS:{float frame.TotalDps:F1}/s | {progressText} | Reb:{frame.RebootCount}{prestigeSuffix} | x{frame.TokenMultiplier:F1}",
        Vector2(20f, 36f),
        0.88f,
        tint = Mibo.Color.rgb 235uy 240uy 248uy,
        layer = Layers.Labels
      )
      .drop()

    let stamBarX = 830f
    let stamBarY = 36f
    let stamBarW = 230f

    let stamColor =
      if frame.StaminaRatio > 0.55f then
        Mibo.Color.rgb 62uy 215uy 235uy
      elif frame.StaminaRatio > 0.28f then
        Mibo.Color.rgb 245uy 186uy 66uy
      else
        Mibo.Color.rgb 240uy 76uy 92uy

    let drainLabel =
      if float frame.StaminaDrainPerSec > 0.1 then
        $" (-{float frame.StaminaDrainPerSec:F1}/s)"
      else
        " (Regen)"

    buffer
      .text(
        font,
        $"HEAP STAMINA {int(ceil(float frame.Stamina))}/{int frame.MaxStamina}{drainLabel}",
        Vector2(stamBarX, 14f),
        0.85f,
        tint = stamColor,
        layer = Layers.Labels
      )
      .fillRect(
        stamBarX,
        stamBarY,
        stamBarW,
        14f,
        Mibo.Color.rgb 28uy 32uy 46uy,
        layer = Layers.UiPanel
      )
      .fillRect(
        stamBarX + 2f,
        stamBarY + 2f,
        (stamBarW - 4f) * frame.StaminaRatio,
        10f,
        stamColor,
        layer = Layers.UiPanel
      )
      .drop()

    let modeBg, modeText =
      match frame.ControlMode with
      | AutoPilot -> Mibo.Color.rgb 36uy 118uy 96uy, "AUTO-PILOT"
      | Manual -> Mibo.Color.rgb 48uy 84uy 148uy, "MANUAL MOVE"

    buffer
      .fillRect(1080f, 14f, 180f, 36f, modeBg, layer = Layers.UiPanel)
      .text(
        font,
        modeText,
        Vector2(1112f, 23f),
        0.95f,
        tint = Mibo.Color.rgb 255uy 255uy 255uy,
        layer = Layers.Labels
      )
      .drop()

    if frame.ControlMode = Manual && frame.IdleTimer > 0.05f then
      let ratio =
        Math.Clamp(frame.IdleTimer / PartyMovement.AutoMoveDelay, 0f, 1f)

      buffer
        .fillRect(
          1084f,
          44f,
          172f * ratio,
          4f,
          Mibo.Color.rgb 110uy 235uy 190uy,
          layer = Layers.UiPanel
        )
        .drop()

    if frame.BossAlive then
      let bx = 420f
      let by = 82f
      let bw = 440f

      buffer
        .fillRect(
          bx - 8f,
          by - 22f,
          bw + 16f,
          44f,
          Mibo.Color.rgb 32uy 16uy 24uy,
          layer = Layers.UiPanel
        )
        .text(
          font,
          $"BOSS: {frame.Stage.CompanyName} - {frame.Stage.BlockerName} ({int(ceil(float frame.BossHp))}/{int(ceil(float frame.BossMaxHp))})",
          Vector2(bx, by - 18f),
          0.85f,
          tint = Mibo.Color.rgb 255uy 220uy 220uy,
          layer = Layers.Labels
        )
        .fillRect(
          bx,
          by + 4f,
          bw,
          10f,
          Mibo.Color.rgb 52uy 24uy 34uy,
          layer = Layers.UiPanel
        )
        .fillRect(
          bx,
          by + 4f,
          bw * frame.BossHpRatio,
          10f,
          Mibo.Color.rgb 240uy 68uy 96uy,
          layer = Layers.UiPanel
        )
        .drop()
    elif frame.CanPrestige then
      buffer
        .fillRect(
          370f,
          76f,
          540f,
          34f,
          Mibo.Color.rgb 98uy 52uy 168uy,
          layer = Layers.UiPanel
        )
        .text(
          font,
          $"OPEN RSI READY - PRESS [P] (+{frame.PendingShards} SHARDS)",
          Vector2(412f, 85f),
          0.95f,
          tint = Mibo.Color.rgb 245uy 236uy 255uy,
          layer = Layers.Labels
        )
        .drop()
    elif frame.CanBreakthrough then
      buffer
        .fillRect(
          460f,
          76f,
          360f,
          34f,
          Mibo.Color.rgb 42uy 156uy 108uy,
          layer = Layers.UiPanel
        )
        .text(
          font,
          "STAGE CLEARED - PRESS ENTER!",
          Vector2(500f, 85f),
          1.0f,
          tint = Mibo.Color.rgb 255uy 255uy 255uy,
          layer = Layers.Labels
        )
        .drop()

    if frame.RebootFlash > 0.05f then
      let alpha = byte(Math.Clamp(frame.RebootFlash * 105f, 0f, 105f))

      buffer
        .fillRect(
          0f,
          66f,
          1280f,
          528f,
          {
            R = 235uy
            G = 62uy
            B = 104uy
            A = alpha
          },
          layer = Layers.UiPanel
        )
        .drop()

    match frame.ActiveDebuffName with
    | ValueSome name ->
      buffer
        .fillRect(
          20f,
          76f,
          280f,
          28f,
          Mibo.Color.rgb 142uy 34uy 56uy,
          layer = Layers.UiPanel
        )
        .text(
          font,
          $"DEBUFF: {name}",
          Vector2(30f, 83f),
          0.9f,
          tint = Mibo.Color.rgb 255uy 236uy 210uy,
          layer = Layers.Labels
        )
        .drop()
    | ValueNone -> ()

    let trayTop = UpgradeTray.TopY

    buffer
      .fillRect(
        0f,
        trayTop - 8f,
        1280f,
        206f,
        Mibo.Color.rgb 14uy 17uy 26uy,
        layer = Layers.UiPanel
      )
      .drop()

    let tabs = [|
      GlobalTab, "[F1] GLOBAL"
      SquadTab, "[F2] SQUAD"
      AutoTab, "[F3] AUTO"
    |]

    tabs
    |> Array.iteri(fun i (tab, label) ->
      let struct (tx, ty, tw, th) = UpgradeTray.tabBounds i
      let isActive = frame.ActiveTab = tab

      let tbg =
        if isActive then
          Mibo.Color.rgb 42uy 76uy 122uy
        else
          Mibo.Color.rgb 22uy 27uy 40uy

      let tbd =
        if isActive then
          Mibo.Color.rgb 110uy 210uy 255uy
        else
          Mibo.Color.rgb 56uy 66uy 88uy

      buffer
        .fillRect(tx, ty, tw, th, tbg, layer = Layers.UiPanel)
        .rectOutline(
          tx,
          ty,
          tw,
          th,
          tbd,
          thickness = 1.2f,
          layer = Layers.UiPanel
        )
        .text(
          font,
          label,
          Vector2(MathF.Round(tx + 12f), MathF.Round(ty + 6f)),
          0.8f,
          tint = Mibo.Color.rgb 240uy 246uy 255uy,
          layer = Layers.Labels
        )
        .drop())

    let advText = if frame.AutoAdvance then "ADV" else "FARM"
    let polLabel = Automation.policyLabel frame.AutoPolicy

    buffer
      .fillRect(
        456f,
        UpgradeTray.TabY,
        804f,
        UpgradeTray.TabH,
        {
          R = 12uy
          G = 16uy
          B = 26uy
          A = 225uy
        },
        layer = Layers.UiPanel
      )
      .text(
        font,
        $"{polLabel} | {advText}",
        Vector2(464f, MathF.Round(UpgradeTray.TabY + 5f)),
        0.72f,
        tint = Mibo.Color.rgb 170uy 225uy 215uy,
        layer = Layers.Labels
      )
      .drop()

    frame.SkillSlots
    |> Array.iteri(fun idx slot ->
      let sx = 660f + float32 idx * 100f
      let sy = UpgradeTray.TabY + 2f
      let sw = 96f
      let sh = UpgradeTray.TabH - 4f

      let sbg =
        if not slot.Unlocked then Mibo.Color.rgb 24uy 24uy 32uy
        elif slot.Ready then Mibo.Color.rgb 32uy 92uy 118uy
        else Mibo.Color.rgb 32uy 36uy 48uy

      let sbd =
        if not slot.Unlocked then Mibo.Color.rgb 52uy 54uy 66uy
        elif slot.Ready then Mibo.Color.rgb 96uy 232uy 255uy
        else Mibo.Color.rgb 72uy 82uy 102uy

      let label =
        if not slot.Unlocked then
          $"[{slot.HotkeyLabel}] LOCK"
        elif slot.Ready then
          $"[{slot.HotkeyLabel}] {slot.Name}"
        else
          $"[{slot.HotkeyLabel}] {int(ceil(float slot.CooldownLeft))}s"

      buffer
        .fillRect(sx, sy, sw, sh, sbg, layer = Layers.UiPanel)
        .rectOutline(
          sx,
          sy,
          sw,
          sh,
          sbd,
          thickness = 1.0f,
          layer = Layers.UiPanel
        )
        .text(
          font,
          label,
          Vector2(MathF.Round(sx + 6f), MathF.Round(sy + 4f)),
          0.74f,
          tint = Mibo.Color.rgb 240uy 248uy 255uy,
          layer = Layers.Labels
        )
        .drop())

    match frame.ActiveTab with
    | AutoTab ->
      Automation.allPolicies
      |> Array.iteri(fun idx policy ->
        let struct (cx, cy, cw, ch) = UpgradeTray.cardBounds idx
        let isSelected = frame.AutoPolicy = policy

        let bg =
          if isSelected then
            Mibo.Color.rgb 36uy 108uy 92uy
          else
            Mibo.Color.rgb 26uy 30uy 42uy

        let border =
          if isSelected then
            Mibo.Color.rgb 110uy 245uy 205uy
          else
            Mibo.Color.rgb 62uy 70uy 92uy

        buffer
          .fillRect(cx, cy, cw, ch, bg, layer = Layers.UiPanel)
          .rectOutline(
            cx,
            cy,
            cw,
            ch,
            border,
            thickness = 1.5f,
            layer = Layers.UiPanel
          )
          .text(
            font,
            $"[{idx + 1}] {Automation.policyLabel policy}",
            Vector2(MathF.Round(cx + 12f), MathF.Round(cy + 16f)),
            0.85f,
            tint = Mibo.Color.rgb 245uy 248uy 255uy,
            layer = Layers.Labels
          )
          .text(
            font,
            (if isSelected then "ACTIVE POLICY" else "Click or press key"),
            Vector2(MathF.Round(cx + 12f), MathF.Round(cy + 40f)),
            0.72f,
            tint = Mibo.Color.rgb 184uy 216uy 205uy,
            layer = Layers.Labels
          )
          .drop())

      let struct (ax, ay, aw, ah) = UpgradeTray.cardBounds 7

      let abg =
        if frame.AutoAdvance then
          Mibo.Color.rgb 42uy 96uy 136uy
        else
          Mibo.Color.rgb 56uy 44uy 36uy

      let aborder =
        if frame.AutoAdvance then
          Mibo.Color.rgb 110uy 210uy 255uy
        else
          Mibo.Color.rgb 240uy 180uy 82uy

      let aTitle =
        if frame.AutoAdvance then
          "[8] Auto-Advance: ON"
        else
          "[8] Auto-Advance: FARM"

      let aSub =
        if frame.AutoAdvance then
          "Enters next stage on clear"
        else
          "Stays to farm current stage"

      buffer
        .fillRect(ax, ay, aw, ah, abg, layer = Layers.UiPanel)
        .rectOutline(
          ax,
          ay,
          aw,
          ah,
          aborder,
          thickness = 1.5f,
          layer = Layers.UiPanel
        )
        .text(
          font,
          aTitle,
          Vector2(MathF.Round(ax + 12f), MathF.Round(ay + 16f)),
          0.85f,
          tint = Mibo.Color.rgb 245uy 248uy 255uy,
          layer = Layers.Labels
        )
        .text(
          font,
          aSub,
          Vector2(MathF.Round(ax + 12f), MathF.Round(ay + 40f)),
          0.72f,
          tint = Mibo.Color.rgb 220uy 225uy 236uy,
          layer = Layers.Labels
        )
        .drop()
    | GlobalTab
    | SquadTab ->
      let cards =
        match frame.ActiveTab with
        | SquadTab -> frame.SquadCards
        | _ -> frame.GlobalCards

      cards
      |> Array.iteri(fun idx card ->
        let struct (cx, cy, cw, ch) = UpgradeTray.cardBounds idx

        let bg =
          if card.IsLocked then Mibo.Color.rgb 22uy 22uy 28uy
          elif card.IsMaxed then Mibo.Color.rgb 36uy 56uy 48uy
          elif card.Affordable then Mibo.Color.rgb 36uy 56uy 92uy
          else Mibo.Color.rgb 26uy 30uy 42uy

        let border =
          if card.IsLocked then Mibo.Color.rgb 48uy 48uy 62uy
          elif card.Affordable then Mibo.Color.rgb 110uy 205uy 255uy
          else Mibo.Color.rgb 62uy 70uy 92uy

        let costLabel =
          if card.IsLocked then
            match card.Def.Scope with
            | LanguageUpgrade owner -> $"LOCKED (Recruit %A{owner})"
            | GlobalUpgrade -> "LOCKED"
          elif card.IsMaxed then
            "MAX"
          else
            $"{int card.NextCost} tok"

        let titleColor =
          if card.IsLocked then
            Mibo.Color.rgb 136uy 140uy 156uy
          else
            Mibo.Color.rgb 245uy 248uy 255uy

        let costColor =
          if card.IsLocked then
            Mibo.Color.rgb 190uy 118uy 128uy
          else
            Mibo.Color.rgb 250uy 214uy 110uy

        buffer
          .fillRect(cx, cy, cw, ch, bg, layer = Layers.UiPanel)
          .rectOutline(
            cx,
            cy,
            cw,
            ch,
            border,
            thickness = 1.5f,
            layer = Layers.UiPanel
          )
          .text(
            font,
            $"[{card.Def.Hotkey}] {card.Def.Name} (Lv.{int card.Level})",
            Vector2(MathF.Round(cx + 10f), MathF.Round(cy + 8f)),
            0.78f,
            tint = titleColor,
            layer = Layers.Labels
          )
          .text(
            font,
            card.Def.Subtitle,
            Vector2(MathF.Round(cx + 10f), MathF.Round(cy + 29f)),
            0.72f,
            tint = Mibo.Color.rgb 184uy 196uy 218uy,
            layer = Layers.Labels
          )
          .text(
            font,
            costLabel,
            Vector2(MathF.Round(cx + 10f), MathF.Round(cy + 48f)),
            0.80f,
            tint = costColor,
            layer = Layers.Labels
          )
          .drop())

    buffer
      .text(
        font,
        frame.StatusBanner,
        Vector2(20f, 766f),
        0.9f,
        tint = Mibo.Color.rgb 165uy 225uy 200uy,
        layer = Layers.Labels
      )
      .drop()

  let drawMinimap(frame: Frame.RenderFrame, buffer: RenderBuffer2D) : unit =
    let mapSize = 112f
    let mx = 1148f
    let my = 80f
    let w = max 1f (float32 frame.Arena.Width)
    let h = max 1f (float32 frame.Arena.Height)
    let sx = mapSize / w
    let sy = mapSize / h

    buffer
      .fillRect(
        mx - 4f,
        my - 4f,
        mapSize + 8f,
        mapSize + 8f,
        {
          R = 10uy
          G = 13uy
          B = 22uy
          A = 210uy
        },
        layer = Layers.UiPanel
      )
      .rectOutline(
        mx - 4f,
        my - 4f,
        mapSize + 8f,
        mapSize + 8f,
        Mibo.Color.rgb 70uy 118uy 156uy,
        thickness = 1.2f,
        layer = Layers.UiPanel
      )
      .drop()

    for gate in frame.Arena.SpawnGateCells do
      let struct (gx, gy) = gate

      buffer
        .fillRect(
          mx + float32 gx * sx - 1.5f,
          my + float32 gy * sy - 1.5f,
          3f,
          3f,
          Mibo.Color.rgb 168uy 52uy 78uy,
          layer = Layers.UiPanel
        )
        .drop()

    for e in frame.Enemies do
      let ex = mx + e.Pos.X * sx
      let ey = my + e.Pos.Y * sy

      let sz, col =
        match e.Kind with
        | StageBoss -> 5f, Mibo.Color.rgb 255uy 210uy 72uy
        | _ -> 2.4f, Mibo.Color.rgb 235uy 76uy 92uy

      buffer
        .fillRect(
          ex - sz * 0.5f,
          ey - sz * 0.5f,
          sz,
          sz,
          col,
          layer = Layers.Labels
        )
        .drop()

    let px = mx + frame.PartyPos.X * sx
    let py = my + frame.PartyPos.Y * sy

    buffer
      .fillRect(
        px - 2.5f,
        py - 2.5f,
        5f,
        5f,
        Mibo.Color.rgb 72uy 225uy 255uy,
        layer = Layers.Labels
      )
      .drop()

  let view
    (ctx: GameContext)
    (frame: Frame.RenderFrame)
    (buffer: RenderBuffer2D)
    : unit =
    let assets = GameContext.getService<IAssets> ctx
    let font = assets.Font fontPath

    buffer.setSamplerState(
      SamplerState.LinearClamp,
      layer = Layers.Backdrop - 2<RenderLayer>
    )
    |> ignore

    buffer.setSamplerState(
      SamplerState.LinearClamp,
      layer = Layers.EntitiesBase
    )
    |> ignore

    buffer.setSamplerState(SamplerState.LinearClamp, layer = Layers.Labels)
    |> ignore

    drawSkybox(frame, assets, buffer)

    drawFloor(frame, buffer)
    drawArenaOverlays(frame, buffer)
    drawHazards(frame, buffer)
    drawSkillWaves(frame, buffer)
    drawMoveTarget(frame, buffer)
    drawTokenShards(frame, buffer)

    frame.ActiveHeroes
    |> Array.iteri(fun idx hero ->
      drawHero(
        {
          Hero = hero
          Index = idx
          Frame = frame
          Assets = assets
          Font = font
        },
        buffer
      ))

    for e in frame.Enemies do
      if
        IsoMath.isPointVisible(
          e.Pos,
          frame.CameraPos,
          viewportCenter,
          1280f,
          620f,
          120f
        )
      then
        drawEnemy(
          {
            Enemy = e
            Frame = frame
            Assets = assets
            Font = font
          },
          buffer
        )

    drawProjectilesAndBeams(frame, buffer)
    drawAmbientMotes(frame, buffer)
    drawParticles(frame, buffer)
    drawFloatingTexts(frame, font, buffer)
    drawHud(frame, font, buffer)
    drawMinimap(frame, buffer)

    if frame.TransitionAlpha > 0.005f then
      let a = byte(Math.Clamp(frame.TransitionAlpha * 255f, 0f, 255f))

      buffer
        .fillRect(
          0f,
          0f,
          1280f,
          800f,
          { R = 4uy; G = 6uy; B = 12uy; A = a },
          layer = Layers.Labels + 50<RenderLayer>
        )
        .drop()
