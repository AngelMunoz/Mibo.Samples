module OpenWeights.Content.Builder

open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let hudFontProcessor() =
  let processor = FontDescriptionProcessor()
  processor.PremultiplyAlpha <- true
  processor.TextureFormat <- TextureProcessorOutputFormat.Compressed
  processor

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "Fonts/Monogram.spritefont",
      "Fonts/Monogram",
      FontDescriptionImporter(),
      hudFontProcessor()
    )

    // New OpenWeights textures, spritesheets, and audio under assets/openweights/
    // will be registered here as each milestone's visual assets land.
    content :> IContentCollection
