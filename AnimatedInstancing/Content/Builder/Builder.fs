module AnimatedInstancing.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private fontDescription0() =
  let p = FontDescriptionProcessor()
  p.PremultiplyAlpha <- true
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p.Version <- "3.8.5.0"
  p

let private texture1() =
  let p = TextureProcessor()
  p.ColorKeyColor <- Color(255uy, 0uy, 255uy, 255uy)
  p.ColorKeyEnabled <- true
  p.GenerateMipmaps <- false
  p.PremultiplyAlpha <- true
  p.ResizeToPowerOfTwo <- false
  p.MakeSquare <- false
  p.TextureFormat <- TextureProcessorOutputFormat.Color
  p.Version <- "3.8.5.0"
  p

let private model0() =
  let p = ModelProcessor()
  p.ColorKeyColor <- Color(0uy, 0uy, 0uy, 0uy)
  p.ColorKeyEnabled <- true
  p.DefaultEffect <- MaterialProcessorDefaultEffect.SkinnedEffect
  p.GenerateMipmaps <- true
  p.GenerateTangentFrames <- false
  p.PremultiplyTextureAlpha <- true
  p.PremultiplyVertexColors <- true
  p.ResizeTexturesToPowerOfTwo <- false
  p.RotationX <- 0f
  p.RotationY <- 0f
  p.RotationZ <- 0f
  p.Scale <- 1f
  p.SwapWindingOrder <- false
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p.Version <- "3.8.5.0"
  p

let private models1 = [|
  "kaykit_character_animations/Rig_Large_General.glb",
  "kaykit_character_animations/Rig_Large_General"
  "kaykit_character_animations/Rig_Large_MovementBasic.glb",
  "kaykit_character_animations/Rig_Large_MovementBasic"
  "kaykit_character_animations/Rig_Medium_General.glb",
  "kaykit_character_animations/Rig_Medium_General"
  "kaykit_character_animations/Rig_Medium_MovementBasic.glb",
  "kaykit_character_animations/Rig_Medium_MovementBasic"
|]

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "Fonts/Monogram-24.spritefont",
      "diagnostics",
      FontDescriptionImporter(),
      fontDescription0()
    )

    content.Include(
      "kaykit_character_animations/Textures/mannequin_texture.png",
      "mannequin_texture.png",
      TextureImporter(),
      texture1()
    )

    for src, dst in models1 do
      content.Include(src, dst, FbxImporter(), model0())

    content :> IContentCollection
