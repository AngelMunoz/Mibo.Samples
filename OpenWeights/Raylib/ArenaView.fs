namespace OpenWeights.RaylibHost

open System
open System.Numerics
open Mibo
open Mibo.Elmish
open Mibo.Elmish.Graphics
open Mibo.Elmish.Graphics2D
open Mibo.Layout
open Raylib_cs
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
  let UiPanel = 1000<RenderLayer>

  [<Literal>]
  let Labels = 2000<RenderLayer>

module Fonts =
  let mutable crisp = false

  let hud() : Font =
    let font = Raylib.GetFontDefault()

    if not crisp then
      Raylib.SetTextureFilter(font.Texture, TextureFilter.Point)
      crisp <- true

    font

module ArenaView =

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

  /// Draws a filled quad with consistent CCW winding in Y-down screen space.
  let fillQuad(args: QuadArgs, buffer: RenderBuffer2D) : unit =
    buffer
      .triangle(args.A, args.B, args.C, args.Color, layer = args.Layer)
      .triangle(args.A, args.C, args.D, args.Color, layer = args.Layer)
      .drop()

  let diamondAt(center: Vector2) : IsoDiamond = {
    Top = Vector2(center.X, center.Y - hh)
    Left = Vector2(center.X - hw, center.Y)
    Bottom = Vector2(center.X, center.Y + hh)
    Right = Vector2(center.X + hw, center.Y)
  }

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
    let raw = int(MathF.Round(IsoMath.depthOf worldPos * 10f))

    LanguagePrimitives.Int32WithMeasure<RenderLayer>(
      int Layers.EntitiesBase + Math.Clamp(raw, 0, 800)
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

    let lineCol =
      match company with
      | ClosedAI -> Mibo.Color.rgb 24uy 30uy 44uy
      | Misantropic -> Mibo.Color.rgb 48uy 36uy 34uy

    for y in 0 .. grid.Height - 1 do
      for x in 0 .. grid.Width - 1 do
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
        let col = tileColor(company, tile)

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

  let drawArenaOverlays
    (frame: Frame.RenderFrame, buffer: RenderBuffer2D)
    : unit =
    let company = frame.Stage.Company
    let arena = frame.Arena.Arena

    for y in 0 .. arena.Height - 1 do
      for x in 0 .. arena.Width - 1 do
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

  let formationOffsets: Vector2[] = [|
    Vector2(0f, 0f)
    Vector2(-0.85f, 0.35f)
    Vector2(0.35f, -0.85f)
    Vector2(-1.3f, -0.35f)
    Vector2(-0.35f, -1.3f)
  |]

  let drawHeroes
    (frame: Frame.RenderFrame, font: Font, buffer: RenderBuffer2D)
    : unit =
    let lunge = frame.AttackPulse * 10f * frame.PartyFacing

    frame.ActiveHeroes
    |> Array.iteri(fun idx hero ->
      let offset = formationOffsets[idx % formationOffsets.Length]
      let worldPos = frame.PartyPos + offset

      let ground =
        IsoMath.worldToScreen(worldPos, frame.CameraPos, viewportCenter)

      let bob = abs(MathF.Sin(frame.WalkPhase + float32 idx * 1.1f)) * 5f
      let layer = depthLayer worldPos
      let struct (r, g, b) = hero.AccentRgb
      let bodyCol = Mibo.Color.rgb r g b

      // Ground shadow
      buffer.fillEllipse(
        int ground.X,
        int ground.Y,
        16f,
        8f,
        { R = 0uy; G = 0uy; B = 0uy; A = 120uy },
        layer = Layers.Shadows
      )
      |> ignore

      // Stylized chibi body + head silhouette placeholder
      let cx = ground.X + lunge
      let cy = ground.Y - bob

      buffer
        .fillRect(cx - 11f, cy - 26f, 22f, 22f, bodyCol, layer = layer)
        .fillRect(
          cx - 12f,
          cy - 44f,
          24f,
          20f,
          scaleColor(bodyCol, 1.18f),
          layer = layer
        )
        .rectOutline(
          cx - 12f,
          cy - 44f,
          24f,
          40f,
          Mibo.Color.rgb 240uy 246uy 255uy,
          thickness = 1.5f,
          layer = layer
        )
        .text(
          font,
          hero.Name,
          Vector2(cx - 10f, cy - 60f),
          14f,
          tint = Mibo.Color.rgb 255uy 255uy 255uy,
          layer = Layers.Labels
        )
        .drop())

  let drawBoss
    (frame: Frame.RenderFrame, font: Font, buffer: RenderBuffer2D)
    : unit =
    let worldPos = IsoMath.cellCenter frame.Arena.BossAnchorCell

    let ground =
      IsoMath.worldToScreen(worldPos, frame.CameraPos, viewportCenter)

    let hover = MathF.Sin(frame.Elapsed * 2.8f) * 5f
    let layer = depthLayer worldPos

    let bodyColor =
      if frame.HitFlash > 0.1f then
        Mibo.Color.rgb 255uy 150uy 150uy
      else
        match frame.Stage.Company with
        | ClosedAI -> Mibo.Color.rgb 210uy 56uy 86uy
        | Misantropic -> Mibo.Color.rgb 196uy 92uy 52uy

    // Boss shadow + pulsing threat ring
    buffer.fillEllipse(
      int ground.X,
      int ground.Y,
      36f,
      18f,
      { R = 0uy; G = 0uy; B = 0uy; A = 140uy },
      layer = Layers.Shadows
    )
    |> ignore

    drawDiamondOutline(
      {
        Center = ground
        Scale = 1.35f + 0.08f * MathF.Sin(frame.Elapsed * 4f)
        Color = bodyColor
        Layer = Layers.GroundMarker
      },
      buffer
    )

    // Extruded 2.5D boss monolith placeholder
    let bossY = ground.Y - 12f + hover

    buffer
      .fillRect(ground.X - 28f, bossY - 68f, 56f, 68f, bodyColor, layer = layer)
      .rectOutline(
        ground.X - 28f,
        bossY - 68f,
        56f,
        68f,
        Mibo.Color.rgb 255uy 225uy 210uy,
        thickness = 2f,
        layer = layer
      )
      .text(
        font,
        frame.Stage.BlockerName,
        Vector2(ground.X - 38f, bossY - 90f),
        14f,
        tint = Mibo.Color.rgb 255uy 236uy 220uy,
        layer = Layers.Labels
      )
      .drop()

    let barW = 124f
    let barX = ground.X - barW * 0.5f
    let barY = bossY - 106f

    buffer
      .fillRect(
        barX,
        barY,
        barW,
        12f,
        Mibo.Color.rgb 28uy 18uy 24uy,
        layer = Layers.UiPanel
      )
      .fillRect(
        barX + 2f,
        barY + 2f,
        (barW - 4f) * frame.EnemyHpRatio,
        8f,
        Mibo.Color.rgb 240uy 82uy 104uy,
        layer = Layers.UiPanel
      )
      .text(
        font,
        $"HP {int(ceil(float frame.EnemyHp))}/{int frame.EnemyMaxHp}",
        Vector2(barX, barY - 14f),
        11f,
        tint = Mibo.Color.rgb 245uy 245uy 250uy,
        layer = Layers.Labels
      )
      .drop()

  let drawHud
    (frame: Frame.RenderFrame, font: Font, buffer: RenderBuffer2D)
    : unit =
    buffer
      .fillRect(
        0f,
        0f,
        1280f,
        64f,
        Mibo.Color.rgb 14uy 17uy 26uy,
        layer = Layers.UiPanel
      )
      .text(
        font,
        $"OPENWEIGHTS - {frame.Stage.CompanyName} | {frame.Stage.Title}",
        Vector2(20f, 10f),
        19f,
        tint = Mibo.Color.rgb 120uy 210uy 255uy,
        layer = Layers.Labels
      )
      .text(
        font,
        $"Tokens: {int frame.Tokens}   |   DPS: {float frame.TotalDps:F1}/s   |   Click: {float frame.ClickPower:F0}   |   Clears: {frame.KillsInStage}/{frame.Stage.KillsToBreakthrough}",
        Vector2(20f, 36f),
        15f,
        tint = Mibo.Color.rgb 235uy 240uy 248uy,
        layer = Layers.Labels
      )
      .drop()

    // Control mode badge (Manual vs Auto-Pilot + idle countdown bar)
    let modeBg, modeText =
      match frame.ControlMode with
      | AutoPilot -> Mibo.Color.rgb 36uy 118uy 96uy, "AUTO-PILOT"
      | Manual -> Mibo.Color.rgb 48uy 84uy 148uy, "MANUAL MOVE"

    buffer
      .fillRect(1080f, 12f, 180f, 36f, modeBg, layer = Layers.UiPanel)
      .text(
        font,
        modeText,
        Vector2(1106f, 20f),
        14f,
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
          42f,
          172f * ratio,
          4f,
          Mibo.Color.rgb 110uy 235uy 190uy,
          layer = Layers.UiPanel
        )
        .drop()

    if frame.CanBreakthrough then
      buffer
        .fillRect(
          805f,
          12f,
          262f,
          36f,
          Mibo.Color.rgb 46uy 158uy 108uy,
          layer = Layers.UiPanel
        )
        .text(
          font,
          "ENTER: NEXT STAGE!",
          Vector2(832f, 21f),
          15f,
          tint = Mibo.Color.rgb 255uy 255uy 255uy,
          layer = Layers.Labels
        )
        .drop()

    let trayTop = 602f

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

    frame.UpgradeCards
    |> Array.iteri(fun idx card ->
      let col = idx % 4
      let row = idx / 4
      let cx = 20f + float32 col * 312f
      let cy = trayTop + float32 row * 78f

      let bg =
        if card.IsMaxed then Mibo.Color.rgb 36uy 56uy 48uy
        elif card.Affordable then Mibo.Color.rgb 36uy 56uy 92uy
        else Mibo.Color.rgb 26uy 30uy 42uy

      let border =
        if card.Affordable then
          Mibo.Color.rgb 110uy 205uy 255uy
        else
          Mibo.Color.rgb 62uy 70uy 92uy

      let costLabel =
        if card.IsMaxed then "MAX" else $"{int card.NextCost} tok"

      buffer
        .fillRect(cx, cy, 300f, 70f, bg, layer = Layers.UiPanel)
        .rectOutline(
          cx,
          cy,
          300f,
          70f,
          border,
          thickness = 1.5f,
          layer = Layers.UiPanel
        )
        .text(
          font,
          $"[{card.Def.Hotkey}] {card.Def.Name} (Lv.{int card.Level})",
          Vector2(cx + 10f, cy + 8f),
          15f,
          tint = Mibo.Color.rgb 245uy 248uy 255uy,
          layer = Layers.Labels
        )
        .text(
          font,
          card.Def.Subtitle,
          Vector2(cx + 10f, cy + 29f),
          12f,
          tint = Mibo.Color.rgb 184uy 196uy 218uy,
          layer = Layers.Labels
        )
        .text(
          font,
          costLabel,
          Vector2(cx + 10f, cy + 48f),
          13f,
          tint = Mibo.Color.rgb 250uy 214uy 110uy,
          layer = Layers.Labels
        )
        .drop())

    buffer
      .text(
        font,
        frame.StatusBanner,
        Vector2(20f, 766f),
        14f,
        tint = Mibo.Color.rgb 165uy 225uy 200uy,
        layer = Layers.Labels
      )
      .drop()

  let view
    (_ctx: GameContext)
    (frame: Frame.RenderFrame)
    (buffer: RenderBuffer2D)
    : unit =
    let font = Fonts.hud()

    buffer
      .fillRect(
        0f,
        0f,
        1280f,
        800f,
        bgColor frame.Stage.Company,
        layer = Layers.Backdrop
      )
      .drop()

    drawFloor(frame, buffer)
    drawArenaOverlays(frame, buffer)
    drawMoveTarget(frame, buffer)
    drawHeroes(frame, font, buffer)
    drawBoss(frame, font, buffer)
    drawHud(frame, font, buffer)
