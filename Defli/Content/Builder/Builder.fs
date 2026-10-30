module Defli.Content.Builder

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
  p.PremultiplyAlpha <- true
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p

let private effect2() =
  let p = EffectProcessor()
  p.DebugMode <- EffectProcessorDebugMode.Auto
  p

let private soundEffect3() =
  let p = SoundEffectProcessor()
  p

let private soundEffect4() =
  let p = SoundEffectProcessor()
  p

let private soundEffect5() =
  let p = SoundEffectProcessor()
  p

let private song6() =
  let p = SongProcessor()
  p

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "kenney_tower-defense-top-down/towerDefense_tilesheet.png",
      "kenney_tower-defense-top-down/towerDefense_tilesheet",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_particle_pack/spark_01.png",
      "kenney_particle_pack/spark_01",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_particle_pack/dirt_01.png",
      "kenney_particle_pack/dirt_01",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_smoke_particles/Explosion/explosion03.png",
      "kenney_smoke_particles/Explosion/explosion03",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_smoke_particles/Black smoke/blackSmoke05.png",
      "kenney_smoke_particles/Black smoke/blackSmoke05",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "kenney_smoke_particles/Flash/flash00.png",
      "kenney_smoke_particles/Flash/flash00",
      TextureImporter(),
      texture0()
    )

    content.Include(
      "Fonts/Monogram.spritefont",
      "Fonts/Monogram",
      FontDescriptionImporter(),
      fontDescription1()
    )

    content.Include(
      "shaders/Aura.fx",
      "Shaders/Aura",
      EffectImporter(),
      effect2()
    )

    content.Include(
      "gun_sounds/7.62x39/762x39 Single MP3.mp3",
      "gun_sounds/7.62x39/762x39 Single MP3",
      Mp3Importer(),
      soundEffect3()
    )

    content.Include(
      "explosions/Medium_Explosion_1.ogg",
      "explosions/Medium_Explosion_1",
      OggImporter(),
      soundEffect4()
    )

    content.Include("sfx_jump.ogg", "sfx_jump", OggImporter(), soundEffect4())

    content.Include(
      "explosions/Medium_Explosion_2.ogg",
      "explosions/Medium_Explosion_2",
      OggImporter(),
      soundEffect4()
    )

    content.Include(
      "explosions/Small_Explosion.ogg",
      "explosions/Small_Explosion",
      OggImporter(),
      soundEffect4()
    )

    content.Include(
      "horror_sfx/Scream_Robotic.wav",
      "horror_sfx/Scream_Robotic",
      WavImporter(),
      soundEffect5()
    )

    content.Include(
      "space_music_pack/fx/start-level.wav",
      "space_music_pack/fx/start-level",
      WavImporter(),
      soundEffect5()
    )

    content.Include(
      "horror_sfx/Child laugh.wav",
      "horror_sfx/Child laugh",
      WavImporter(),
      soundEffect5()
    )

    content.Include(
      "space_music_pack/menu.wav",
      "space_music_pack/menu",
      WavImporter(),
      song6()
    )

    content.Include(
      "space_music_pack/battle.wav",
      "space_music_pack/battle",
      WavImporter(),
      song6()
    )

    content :> IContentCollection
