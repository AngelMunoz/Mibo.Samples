module Platformer.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private texture0() =
  let p = TextureProcessor()
  p

let private fontDescription1() =
  let p = FontDescriptionProcessor()
  p

let private soundEffect2() =
  let p = SoundEffectProcessor()
  p

let private song3() =
  let p = SongProcessor()
  p

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "kenney_platformer/Spritesheets/spritesheet-characters-default.png",
      "Spritesheets/Characters",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_platformer/Spritesheets/spritesheet-tiles-default.png",
      "Spritesheets/Tiles",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_platformer/Spritesheets/spritesheet-backgrounds-default.png",
      "Spritesheets/Backgrounds",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_platformer/Spritesheets/spritesheet-enemies-default.png",
      "Spritesheets/Enemies",
      TextureImporter(),
      texture0()
    )

    content.Include("NormalMap.png", "NormalMap", TextureImporter(), texture0())

    content.Include(
      "Fonts/Monogram.spritefont",
      "Fonts/Monogram",
      FontDescriptionImporter(),
      fontDescription1()
    )

    content.Include(
      "sfx_jump.ogg",
      "Sounds/Jump",
      OggImporter(),
      soundEffect2()
    )

    content.Include(
      "space_music_pack/slow-travel.wav",
      "space_music_pack/slow-travel",
      WavImporter(),
      song3()
    )

    content :> IContentCollection
