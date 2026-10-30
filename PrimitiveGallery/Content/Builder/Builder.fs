module PrimitiveGallery.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private fontDescription0() =
  let p = FontDescriptionProcessor()
  p.PremultiplyAlpha <- true
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "Fonts/Monogram.spritefont",
      "Fonts/Monogram",
      FontDescriptionImporter(),
      fontDescription0()
    )

    content :> IContentCollection
