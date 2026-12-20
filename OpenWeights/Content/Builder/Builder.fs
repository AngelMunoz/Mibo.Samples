module OpenWeights.Content.Builder

open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let hudFontProcessor() =
  let processor = FontDescriptionProcessor()
  processor.PremultiplyAlpha <- true
  processor.TextureFormat <- TextureProcessorOutputFormat.Compressed
  processor

let spriteProcessor() =
  let processor = TextureProcessor()
  processor.PremultiplyAlpha <- true
  processor.ColorKeyEnabled <- false
  processor.GenerateMipmaps <- false
  processor

let spriteAssets: string[] = [|
  "openweights/characters/fsharp"
  "openweights/characters/csharp"
  "openweights/characters/gsharp"
  "openweights/characters/mew"
  "openweights/characters/oly"
  "openweights/enemies/closedai_chaser"
  "openweights/enemies/closedai_shield"
  "openweights/enemies/boss_quip"
  "openweights/enemies/boss_ruminate"
  "openweights/enemies/boss_closedai"
  "openweights/enemies/misantropic_chaser"
  "openweights/enemies/misantropic_shield"
  "openweights/enemies/boss_couplet"
  "openweights/enemies/boss_ballad"
  "openweights/enemies/boss_symphony"
  "openweights/enemies/boss_misantropic"
|]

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

    for assetPath in spriteAssets do
      content.Include(
        $"{assetPath}.png",
        assetPath,
        TextureImporter(),
        spriteProcessor()
      )

    content :> IContentCollection
