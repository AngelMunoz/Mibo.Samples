module OpenWeights.Content.Builder

open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let hudFontProcessor() =
  let processor = FontDescriptionProcessor()
  processor.PremultiplyAlpha <- true
  processor.TextureFormat <- TextureProcessorOutputFormat.Color
  processor

let spriteProcessor() =
  let processor = TextureProcessor()
  processor.PremultiplyAlpha <- true
  processor.ColorKeyEnabled <- false
  processor.GenerateMipmaps <- false
  processor

let soundEffectProcessor() = SoundEffectProcessor()

let songProcessor() = SongProcessor()

let spriteAssets: string[] = [|
  "openweights/characters/fsharp"
  "openweights/characters/csharp"
  "openweights/characters/gsharp"
  "openweights/characters/mew"
  "openweights/characters/oly"
  "openweights/characters/fsharp_anim"
  "openweights/characters/csharp_anim"
  "openweights/characters/gsharp_anim"
  "openweights/characters/mew_anim"
  "openweights/characters/oly_anim"
  "openweights/characters/fsharp_8dir"
  "openweights/characters/csharp_8dir"
  "openweights/characters/gsharp_8dir"
  "openweights/characters/mew_8dir"
  "openweights/characters/oly_8dir"
  "openweights/skyboxes/sky_misantropic"
  "openweights/skyboxes/sky_closedai"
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

let sfxAssets: string[] = [|
  "openweights/audio/ow_shoot"
  "openweights/audio/ow_kill"
  "openweights/audio/ow_shard"
  "openweights/audio/ow_upgrade"
  "openweights/audio/ow_skill"
  "openweights/audio/ow_hazard"
  "openweights/audio/ow_boss"
  "openweights/audio/ow_reboot"
  "openweights/audio/ow_clear"
  "openweights/audio/ow_prestige"
|]

let musicAssets: string[] = [|
  "openweights/audio/ow_music_misantropic"
  "openweights/audio/ow_music_closedai"
  "openweights/audio/ow_music_boss"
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

    for sfxPath in sfxAssets do
      content.Include(
        $"{sfxPath}.wav",
        sfxPath,
        WavImporter(),
        soundEffectProcessor()
      )

    content.Include(
      "openweights/audio/ow_ambient.wav",
      "openweights/audio/ow_ambient",
      WavImporter(),
      soundEffectProcessor()
    )

    for musicPath in musicAssets do
      content.Include(
        $"{musicPath}.wav",
        musicPath,
        WavImporter(),
        songProcessor()
      )

    content :> IContentCollection
