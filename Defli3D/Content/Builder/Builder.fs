module Defli3D.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private texture0() =
  let p = TextureProcessor()
  p.GenerateMipmaps <- true
  p.PremultiplyAlpha <- true
  p

let private effect1() =
  let p = EffectProcessor()
  p

let private fontDescription2() =
  let p = FontDescriptionProcessor()
  p.PremultiplyAlpha <- true
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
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

let private model0() =
  let p = ModelProcessor()
  p.ColorKeyColor <- Color(0uy, 0uy, 0uy, 0uy)
  p.ColorKeyEnabled <- true
  p.DefaultEffect <- MaterialProcessorDefaultEffect.BasicEffect
  p.GenerateMipmaps <- true
  p.GenerateTangentFrames <- false
  p.PremultiplyTextureAlpha <- true
  p.PremultiplyVertexColors <- true
  p.ResizeTexturesToPowerOfTwo <- false
  p.RotationX <- 0f
  p.RotationY <- 0f
  p.RotationZ <- 0f
  p.Scale <- 0.01f
  p.SwapWindingOrder <- false
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p

let private models1 = [|
  "kenney_tower_defense_kit/Models/detail-crystal-large.fbx",
  "kenney_tower_defense_kit/Models/detail-crystal-large"
  "kenney_tower_defense_kit/Models/detail-crystal.fbx",
  "kenney_tower_defense_kit/Models/detail-crystal"
  "kenney_tower_defense_kit/Models/detail-dirt-large.fbx",
  "kenney_tower_defense_kit/Models/detail-dirt-large"
  "kenney_tower_defense_kit/Models/detail-dirt.fbx",
  "kenney_tower_defense_kit/Models/detail-dirt"
  "kenney_tower_defense_kit/Models/detail-rocks-large.fbx",
  "kenney_tower_defense_kit/Models/detail-rocks-large"
  "kenney_tower_defense_kit/Models/detail-rocks.fbx",
  "kenney_tower_defense_kit/Models/detail-rocks"
  "kenney_tower_defense_kit/Models/detail-tree-large.fbx",
  "kenney_tower_defense_kit/Models/detail-tree-large"
  "kenney_tower_defense_kit/Models/detail-tree.fbx",
  "kenney_tower_defense_kit/Models/detail-tree"
  "kenney_tower_defense_kit/Models/enemy-ufo-a-weapon.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-a-weapon"
  "kenney_tower_defense_kit/Models/enemy-ufo-a.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-a"
  "kenney_tower_defense_kit/Models/enemy-ufo-b-weapon.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-b-weapon"
  "kenney_tower_defense_kit/Models/enemy-ufo-b.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-b"
  "kenney_tower_defense_kit/Models/enemy-ufo-beam-burst.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-beam-burst"
  "kenney_tower_defense_kit/Models/enemy-ufo-beam.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-beam"
  "kenney_tower_defense_kit/Models/enemy-ufo-c-weapon.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-c-weapon"
  "kenney_tower_defense_kit/Models/enemy-ufo-c.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-c"
  "kenney_tower_defense_kit/Models/enemy-ufo-d-weapon.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-d-weapon"
  "kenney_tower_defense_kit/Models/enemy-ufo-d.fbx",
  "kenney_tower_defense_kit/Models/enemy-ufo-d"
  "kenney_tower_defense_kit/Models/selection-a.fbx",
  "kenney_tower_defense_kit/Models/selection-a"
  "kenney_tower_defense_kit/Models/selection-b.fbx",
  "kenney_tower_defense_kit/Models/selection-b"
  "kenney_tower_defense_kit/Models/spawn-round.fbx",
  "kenney_tower_defense_kit/Models/spawn-round"
  "kenney_tower_defense_kit/Models/spawn-square.fbx",
  "kenney_tower_defense_kit/Models/spawn-square"
  "kenney_tower_defense_kit/Models/tile-bump.fbx",
  "kenney_tower_defense_kit/Models/tile-bump"
  "kenney_tower_defense_kit/Models/tile-corner-inner.fbx",
  "kenney_tower_defense_kit/Models/tile-corner-inner"
  "kenney_tower_defense_kit/Models/tile-corner-large.fbx",
  "kenney_tower_defense_kit/Models/tile-corner-large"
  "kenney_tower_defense_kit/Models/tile-corner-outer.fbx",
  "kenney_tower_defense_kit/Models/tile-corner-outer"
  "kenney_tower_defense_kit/Models/tile-corner-round.fbx",
  "kenney_tower_defense_kit/Models/tile-corner-round"
  "kenney_tower_defense_kit/Models/tile-corner-square.fbx",
  "kenney_tower_defense_kit/Models/tile-corner-square"
  "kenney_tower_defense_kit/Models/tile-crossing.fbx",
  "kenney_tower_defense_kit/Models/tile-crossing"
  "kenney_tower_defense_kit/Models/tile-crystal.fbx",
  "kenney_tower_defense_kit/Models/tile-crystal"
  "kenney_tower_defense_kit/Models/tile-dirt.fbx",
  "kenney_tower_defense_kit/Models/tile-dirt"
  "kenney_tower_defense_kit/Models/tile-end-round.fbx",
  "kenney_tower_defense_kit/Models/tile-end-round"
  "kenney_tower_defense_kit/Models/tile-end.fbx",
  "kenney_tower_defense_kit/Models/tile-end"
  "kenney_tower_defense_kit/Models/tile-hill.fbx",
  "kenney_tower_defense_kit/Models/tile-hill"
  "kenney_tower_defense_kit/Models/tile-river-bridge.fbx",
  "kenney_tower_defense_kit/Models/tile-river-bridge"
  "kenney_tower_defense_kit/Models/tile-river-corner.fbx",
  "kenney_tower_defense_kit/Models/tile-river-corner"
  "kenney_tower_defense_kit/Models/tile-river-slope-large.fbx",
  "kenney_tower_defense_kit/Models/tile-river-slope-large"
  "kenney_tower_defense_kit/Models/tile-river-slope.fbx",
  "kenney_tower_defense_kit/Models/tile-river-slope"
  "kenney_tower_defense_kit/Models/tile-river-straight.fbx",
  "kenney_tower_defense_kit/Models/tile-river-straight"
  "kenney_tower_defense_kit/Models/tile-river-transition.fbx",
  "kenney_tower_defense_kit/Models/tile-river-transition"
  "kenney_tower_defense_kit/Models/tile-river-waterfall.fbx",
  "kenney_tower_defense_kit/Models/tile-river-waterfall"
  "kenney_tower_defense_kit/Models/tile-rock.fbx",
  "kenney_tower_defense_kit/Models/tile-rock"
  "kenney_tower_defense_kit/Models/tile-slope.fbx",
  "kenney_tower_defense_kit/Models/tile-slope"
  "kenney_tower_defense_kit/Models/tile-spawn-end-round.fbx",
  "kenney_tower_defense_kit/Models/tile-spawn-end-round"
  "kenney_tower_defense_kit/Models/tile-spawn-end.fbx",
  "kenney_tower_defense_kit/Models/tile-spawn-end"
  "kenney_tower_defense_kit/Models/tile-spawn-round.fbx",
  "kenney_tower_defense_kit/Models/tile-spawn-round"
  "kenney_tower_defense_kit/Models/tile-spawn.fbx",
  "kenney_tower_defense_kit/Models/tile-spawn"
  "kenney_tower_defense_kit/Models/tile-split.fbx",
  "kenney_tower_defense_kit/Models/tile-split"
  "kenney_tower_defense_kit/Models/tile-straight-slope-large.fbx",
  "kenney_tower_defense_kit/Models/tile-straight-slope-large"
  "kenney_tower_defense_kit/Models/tile-straight-slope.fbx",
  "kenney_tower_defense_kit/Models/tile-straight-slope"
  "kenney_tower_defense_kit/Models/tile-straight.fbx",
  "kenney_tower_defense_kit/Models/tile-straight"
  "kenney_tower_defense_kit/Models/tile-transition.fbx",
  "kenney_tower_defense_kit/Models/tile-transition"
  "kenney_tower_defense_kit/Models/tile-tree-double.fbx",
  "kenney_tower_defense_kit/Models/tile-tree-double"
  "kenney_tower_defense_kit/Models/tile-tree-quad.fbx",
  "kenney_tower_defense_kit/Models/tile-tree-quad"
  "kenney_tower_defense_kit/Models/tile-tree.fbx",
  "kenney_tower_defense_kit/Models/tile-tree"
  "kenney_tower_defense_kit/Models/tile-wide-corner.fbx",
  "kenney_tower_defense_kit/Models/tile-wide-corner"
  "kenney_tower_defense_kit/Models/tile-wide-split.fbx",
  "kenney_tower_defense_kit/Models/tile-wide-split"
  "kenney_tower_defense_kit/Models/tile-wide-straight.fbx",
  "kenney_tower_defense_kit/Models/tile-wide-straight"
  "kenney_tower_defense_kit/Models/tile-wide-transition.fbx",
  "kenney_tower_defense_kit/Models/tile-wide-transition"
  "kenney_tower_defense_kit/Models/tile.fbx",
  "kenney_tower_defense_kit/Models/tile"
  "kenney_tower_defense_kit/Models/tower-round-base.fbx",
  "kenney_tower_defense_kit/Models/tower-round-base"
  "kenney_tower_defense_kit/Models/tower-round-bottom-a.fbx",
  "kenney_tower_defense_kit/Models/tower-round-bottom-a"
  "kenney_tower_defense_kit/Models/tower-round-bottom-b.fbx",
  "kenney_tower_defense_kit/Models/tower-round-bottom-b"
  "kenney_tower_defense_kit/Models/tower-round-bottom-c.fbx",
  "kenney_tower_defense_kit/Models/tower-round-bottom-c"
  "kenney_tower_defense_kit/Models/tower-round-build-a.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-a"
  "kenney_tower_defense_kit/Models/tower-round-build-b.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-b"
  "kenney_tower_defense_kit/Models/tower-round-build-c.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-c"
  "kenney_tower_defense_kit/Models/tower-round-build-d.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-d"
  "kenney_tower_defense_kit/Models/tower-round-build-e.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-e"
  "kenney_tower_defense_kit/Models/tower-round-build-f.fbx",
  "kenney_tower_defense_kit/Models/tower-round-build-f"
  "kenney_tower_defense_kit/Models/tower-round-crystals.fbx",
  "kenney_tower_defense_kit/Models/tower-round-crystals"
  "kenney_tower_defense_kit/Models/tower-round-middle-a.fbx",
  "kenney_tower_defense_kit/Models/tower-round-middle-a"
  "kenney_tower_defense_kit/Models/tower-round-middle-b.fbx",
  "kenney_tower_defense_kit/Models/tower-round-middle-b"
  "kenney_tower_defense_kit/Models/tower-round-middle-c.fbx",
  "kenney_tower_defense_kit/Models/tower-round-middle-c"
  "kenney_tower_defense_kit/Models/tower-round-roof-a.fbx",
  "kenney_tower_defense_kit/Models/tower-round-roof-a"
  "kenney_tower_defense_kit/Models/tower-round-roof-b.fbx",
  "kenney_tower_defense_kit/Models/tower-round-roof-b"
  "kenney_tower_defense_kit/Models/tower-round-roof-c.fbx",
  "kenney_tower_defense_kit/Models/tower-round-roof-c"
  "kenney_tower_defense_kit/Models/tower-round-top-a.fbx",
  "kenney_tower_defense_kit/Models/tower-round-top-a"
  "kenney_tower_defense_kit/Models/tower-round-top-b.fbx",
  "kenney_tower_defense_kit/Models/tower-round-top-b"
  "kenney_tower_defense_kit/Models/tower-round-top-c.fbx",
  "kenney_tower_defense_kit/Models/tower-round-top-c"
  "kenney_tower_defense_kit/Models/tower-square-bottom-a.fbx",
  "kenney_tower_defense_kit/Models/tower-square-bottom-a"
  "kenney_tower_defense_kit/Models/tower-square-bottom-b.fbx",
  "kenney_tower_defense_kit/Models/tower-square-bottom-b"
  "kenney_tower_defense_kit/Models/tower-square-bottom-c.fbx",
  "kenney_tower_defense_kit/Models/tower-square-bottom-c"
  "kenney_tower_defense_kit/Models/tower-square-build-a.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-a"
  "kenney_tower_defense_kit/Models/tower-square-build-b.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-b"
  "kenney_tower_defense_kit/Models/tower-square-build-c.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-c"
  "kenney_tower_defense_kit/Models/tower-square-build-d.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-d"
  "kenney_tower_defense_kit/Models/tower-square-build-e.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-e"
  "kenney_tower_defense_kit/Models/tower-square-build-f.fbx",
  "kenney_tower_defense_kit/Models/tower-square-build-f"
  "kenney_tower_defense_kit/Models/tower-square-middle-a.fbx",
  "kenney_tower_defense_kit/Models/tower-square-middle-a"
  "kenney_tower_defense_kit/Models/tower-square-middle-b.fbx",
  "kenney_tower_defense_kit/Models/tower-square-middle-b"
  "kenney_tower_defense_kit/Models/tower-square-middle-c.fbx",
  "kenney_tower_defense_kit/Models/tower-square-middle-c"
  "kenney_tower_defense_kit/Models/tower-square-roof-a.fbx",
  "kenney_tower_defense_kit/Models/tower-square-roof-a"
  "kenney_tower_defense_kit/Models/tower-square-roof-b.fbx",
  "kenney_tower_defense_kit/Models/tower-square-roof-b"
  "kenney_tower_defense_kit/Models/tower-square-roof-c.fbx",
  "kenney_tower_defense_kit/Models/tower-square-roof-c"
  "kenney_tower_defense_kit/Models/tower-square-top-a.fbx",
  "kenney_tower_defense_kit/Models/tower-square-top-a"
  "kenney_tower_defense_kit/Models/tower-square-top-b.fbx",
  "kenney_tower_defense_kit/Models/tower-square-top-b"
  "kenney_tower_defense_kit/Models/tower-square-top-c.fbx",
  "kenney_tower_defense_kit/Models/tower-square-top-c"
  "kenney_tower_defense_kit/Models/weapon-ammo-arrow.fbx",
  "kenney_tower_defense_kit/Models/weapon-ammo-arrow"
  "kenney_tower_defense_kit/Models/weapon-ammo-boulder.fbx",
  "kenney_tower_defense_kit/Models/weapon-ammo-boulder"
  "kenney_tower_defense_kit/Models/weapon-ammo-bullet.fbx",
  "kenney_tower_defense_kit/Models/weapon-ammo-bullet"
  "kenney_tower_defense_kit/Models/weapon-ammo-cannonball.fbx",
  "kenney_tower_defense_kit/Models/weapon-ammo-cannonball"
  "kenney_tower_defense_kit/Models/weapon-ballista.fbx",
  "kenney_tower_defense_kit/Models/weapon-ballista"
  "kenney_tower_defense_kit/Models/weapon-cannon.fbx",
  "kenney_tower_defense_kit/Models/weapon-cannon"
  "kenney_tower_defense_kit/Models/weapon-catapult.fbx",
  "kenney_tower_defense_kit/Models/weapon-catapult"
  "kenney_tower_defense_kit/Models/weapon-turret.fbx",
  "kenney_tower_defense_kit/Models/weapon-turret"
  "kenney_tower_defense_kit/Models/wood-structure-high-part.fbx",
  "kenney_tower_defense_kit/Models/wood-structure-high-part"
  "kenney_tower_defense_kit/Models/wood-structure-high.fbx",
  "kenney_tower_defense_kit/Models/wood-structure-high"
  "kenney_tower_defense_kit/Models/wood-structure-part.fbx",
  "kenney_tower_defense_kit/Models/wood-structure-part"
  "kenney_tower_defense_kit/Models/wood-structure.fbx",
  "kenney_tower_defense_kit/Models/wood-structure"
|]

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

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

    content.Include("shaders/Aura3D.fx", "Aura", EffectImporter(), effect1())

    content.Include(
      "Fonts/Monogram.spritefont",
      "Fonts/Monogram",
      FontDescriptionImporter(),
      fontDescription2()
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

    for src, dst in models1 do
      content.Include(src, dst, FbxImporter(), model0())

    content :> IContentCollection
