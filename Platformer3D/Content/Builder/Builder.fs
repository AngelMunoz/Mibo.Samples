module Platformer3D.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private soundEffect0() =
  let p = SoundEffectProcessor()
  p.Quality <- ConversionQuality.Best
  p

let private effect1() =
  let p = EffectProcessor()
  p

let private fontDescription2() =
  let p = FontDescriptionProcessor()
  p.PremultiplyAlpha <- true
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p

let private song3() =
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
  p.Scale <- 1f
  p.SwapWindingOrder <- false
  p.TextureFormat <- TextureProcessorOutputFormat.Compressed
  p

let private model1() =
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
  p

let private models1 = [|
  "kenney_platformer-kit/Models/arrow.glb", "kenney_platformer-kit/Models/arrow"
  "kenney_platformer-kit/Models/arrows.glb",
  "kenney_platformer-kit/Models/arrows"
  "kenney_platformer-kit/Models/barrel.glb",
  "kenney_platformer-kit/Models/barrel"
  "kenney_platformer-kit/Models/block-grass-corner-low.glb",
  "kenney_platformer-kit/Models/block-grass-corner-low"
  "kenney_platformer-kit/Models/block-grass-corner-overhang-low.glb",
  "kenney_platformer-kit/Models/block-grass-corner-overhang-low"
  "kenney_platformer-kit/Models/block-grass-corner-overhang.glb",
  "kenney_platformer-kit/Models/block-grass-corner-overhang"
  "kenney_platformer-kit/Models/block-grass-corner.glb",
  "kenney_platformer-kit/Models/block-grass-corner"
  "kenney_platformer-kit/Models/block-grass-curve-half.glb",
  "kenney_platformer-kit/Models/block-grass-curve-half"
  "kenney_platformer-kit/Models/block-grass-curve-low.glb",
  "kenney_platformer-kit/Models/block-grass-curve-low"
  "kenney_platformer-kit/Models/block-grass-curve.glb",
  "kenney_platformer-kit/Models/block-grass-curve"
  "kenney_platformer-kit/Models/block-grass-edge.glb",
  "kenney_platformer-kit/Models/block-grass-edge"
  "kenney_platformer-kit/Models/block-grass-hexagon.glb",
  "kenney_platformer-kit/Models/block-grass-hexagon"
  "kenney_platformer-kit/Models/block-grass-large-slope-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-large-slope-narrow"
  "kenney_platformer-kit/Models/block-grass-large-slope-steep-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-grass-large-slope-steep.glb",
  "kenney_platformer-kit/Models/block-grass-large-slope-steep"
  "kenney_platformer-kit/Models/block-grass-large-slope.glb",
  "kenney_platformer-kit/Models/block-grass-large-slope"
  "kenney_platformer-kit/Models/block-grass-large-tall.glb",
  "kenney_platformer-kit/Models/block-grass-large-tall"
  "kenney_platformer-kit/Models/block-grass-large.glb",
  "kenney_platformer-kit/Models/block-grass-large"
  "kenney_platformer-kit/Models/block-grass-long.glb",
  "kenney_platformer-kit/Models/block-grass-long"
  "kenney_platformer-kit/Models/block-grass-low-hexagon.glb",
  "kenney_platformer-kit/Models/block-grass-low-hexagon"
  "kenney_platformer-kit/Models/block-grass-low-large.glb",
  "kenney_platformer-kit/Models/block-grass-low-large"
  "kenney_platformer-kit/Models/block-grass-low-long.glb",
  "kenney_platformer-kit/Models/block-grass-low-long"
  "kenney_platformer-kit/Models/block-grass-low-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-low-narrow"
  "kenney_platformer-kit/Models/block-grass-low.glb",
  "kenney_platformer-kit/Models/block-grass-low"
  "kenney_platformer-kit/Models/block-grass-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-corner.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-corner"
  "kenney_platformer-kit/Models/block-grass-overhang-edge.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-edge"
  "kenney_platformer-kit/Models/block-grass-overhang-hexagon.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-hexagon"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope"
  "kenney_platformer-kit/Models/block-grass-overhang-large-tall.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large-tall"
  "kenney_platformer-kit/Models/block-grass-overhang-large.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-large"
  "kenney_platformer-kit/Models/block-grass-overhang-long.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-long"
  "kenney_platformer-kit/Models/block-grass-overhang-low-hexagon.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-low-hexagon"
  "kenney_platformer-kit/Models/block-grass-overhang-low-large.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-low-large"
  "kenney_platformer-kit/Models/block-grass-overhang-low-long.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-low-long"
  "kenney_platformer-kit/Models/block-grass-overhang-low-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-low-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-low.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-low"
  "kenney_platformer-kit/Models/block-grass-overhang-narrow.glb",
  "kenney_platformer-kit/Models/block-grass-overhang-narrow"
  "kenney_platformer-kit/Models/block-grass.glb",
  "kenney_platformer-kit/Models/block-grass"
  "kenney_platformer-kit/Models/block-moving-blue.glb",
  "kenney_platformer-kit/Models/block-moving-blue"
  "kenney_platformer-kit/Models/block-moving-large.glb",
  "kenney_platformer-kit/Models/block-moving-large"
  "kenney_platformer-kit/Models/block-moving.glb",
  "kenney_platformer-kit/Models/block-moving"
  "kenney_platformer-kit/Models/block-snow-corner-low.glb",
  "kenney_platformer-kit/Models/block-snow-corner-low"
  "kenney_platformer-kit/Models/block-snow-corner-overhang-low.glb",
  "kenney_platformer-kit/Models/block-snow-corner-overhang-low"
  "kenney_platformer-kit/Models/block-snow-corner-overhang.glb",
  "kenney_platformer-kit/Models/block-snow-corner-overhang"
  "kenney_platformer-kit/Models/block-snow-corner.glb",
  "kenney_platformer-kit/Models/block-snow-corner"
  "kenney_platformer-kit/Models/block-snow-curve-half.glb",
  "kenney_platformer-kit/Models/block-snow-curve-half"
  "kenney_platformer-kit/Models/block-snow-curve-low.glb",
  "kenney_platformer-kit/Models/block-snow-curve-low"
  "kenney_platformer-kit/Models/block-snow-curve.glb",
  "kenney_platformer-kit/Models/block-snow-curve"
  "kenney_platformer-kit/Models/block-snow-edge.glb",
  "kenney_platformer-kit/Models/block-snow-edge"
  "kenney_platformer-kit/Models/block-snow-hexagon.glb",
  "kenney_platformer-kit/Models/block-snow-hexagon"
  "kenney_platformer-kit/Models/block-snow-large-slope-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-large-slope-narrow"
  "kenney_platformer-kit/Models/block-snow-large-slope-steep-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-snow-large-slope-steep.glb",
  "kenney_platformer-kit/Models/block-snow-large-slope-steep"
  "kenney_platformer-kit/Models/block-snow-large-slope.glb",
  "kenney_platformer-kit/Models/block-snow-large-slope"
  "kenney_platformer-kit/Models/block-snow-large-tall.glb",
  "kenney_platformer-kit/Models/block-snow-large-tall"
  "kenney_platformer-kit/Models/block-snow-large.glb",
  "kenney_platformer-kit/Models/block-snow-large"
  "kenney_platformer-kit/Models/block-snow-long.glb",
  "kenney_platformer-kit/Models/block-snow-long"
  "kenney_platformer-kit/Models/block-snow-low-hexagon.glb",
  "kenney_platformer-kit/Models/block-snow-low-hexagon"
  "kenney_platformer-kit/Models/block-snow-low-large.glb",
  "kenney_platformer-kit/Models/block-snow-low-large"
  "kenney_platformer-kit/Models/block-snow-low-long.glb",
  "kenney_platformer-kit/Models/block-snow-low-long"
  "kenney_platformer-kit/Models/block-snow-low-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-low-narrow"
  "kenney_platformer-kit/Models/block-snow-low.glb",
  "kenney_platformer-kit/Models/block-snow-low"
  "kenney_platformer-kit/Models/block-snow-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-corner.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-corner"
  "kenney_platformer-kit/Models/block-snow-overhang-edge.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-edge"
  "kenney_platformer-kit/Models/block-snow-overhang-hexagon.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-hexagon"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope"
  "kenney_platformer-kit/Models/block-snow-overhang-large-tall.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large-tall"
  "kenney_platformer-kit/Models/block-snow-overhang-large.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-large"
  "kenney_platformer-kit/Models/block-snow-overhang-long.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-long"
  "kenney_platformer-kit/Models/block-snow-overhang-low-hexagon.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-low-hexagon"
  "kenney_platformer-kit/Models/block-snow-overhang-low-large.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-low-large"
  "kenney_platformer-kit/Models/block-snow-overhang-low-long.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-low-long"
  "kenney_platformer-kit/Models/block-snow-overhang-low-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-low-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-low.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-low"
  "kenney_platformer-kit/Models/block-snow-overhang-narrow.glb",
  "kenney_platformer-kit/Models/block-snow-overhang-narrow"
  "kenney_platformer-kit/Models/block-snow.glb",
  "kenney_platformer-kit/Models/block-snow"
  "kenney_platformer-kit/Models/bomb.glb", "kenney_platformer-kit/Models/bomb"
  "kenney_platformer-kit/Models/brick.glb", "kenney_platformer-kit/Models/brick"
  "kenney_platformer-kit/Models/button-round.glb",
  "kenney_platformer-kit/Models/button-round"
  "kenney_platformer-kit/Models/button-square.glb",
  "kenney_platformer-kit/Models/button-square"
  "kenney_platformer-kit/Models/chest.glb", "kenney_platformer-kit/Models/chest"
  "kenney_platformer-kit/Models/coin-bronze.glb",
  "kenney_platformer-kit/Models/coin-bronze"
  "kenney_platformer-kit/Models/coin-gold.glb",
  "kenney_platformer-kit/Models/coin-gold"
  "kenney_platformer-kit/Models/coin-silver.glb",
  "kenney_platformer-kit/Models/coin-silver"
  "kenney_platformer-kit/Models/conveyor-belt.glb",
  "kenney_platformer-kit/Models/conveyor-belt"
  "kenney_platformer-kit/Models/crate-item-strong.glb",
  "kenney_platformer-kit/Models/crate-item-strong"
  "kenney_platformer-kit/Models/crate-item.glb",
  "kenney_platformer-kit/Models/crate-item"
  "kenney_platformer-kit/Models/crate-strong.glb",
  "kenney_platformer-kit/Models/crate-strong"
  "kenney_platformer-kit/Models/crate.glb", "kenney_platformer-kit/Models/crate"
  "kenney_platformer-kit/Models/door-large-open.glb",
  "kenney_platformer-kit/Models/door-large-open"
  "kenney_platformer-kit/Models/door-open.glb",
  "kenney_platformer-kit/Models/door-open"
  "kenney_platformer-kit/Models/door-rotate-large.glb",
  "kenney_platformer-kit/Models/door-rotate-large"
  "kenney_platformer-kit/Models/door-rotate.glb",
  "kenney_platformer-kit/Models/door-rotate"
  "kenney_platformer-kit/Models/fence-broken.glb",
  "kenney_platformer-kit/Models/fence-broken"
  "kenney_platformer-kit/Models/fence-corner-curved.glb",
  "kenney_platformer-kit/Models/fence-corner-curved"
  "kenney_platformer-kit/Models/fence-corner.glb",
  "kenney_platformer-kit/Models/fence-corner"
  "kenney_platformer-kit/Models/fence-low-broken.glb",
  "kenney_platformer-kit/Models/fence-low-broken"
  "kenney_platformer-kit/Models/fence-low-corner-curved.glb",
  "kenney_platformer-kit/Models/fence-low-corner-curved"
  "kenney_platformer-kit/Models/fence-low-corner.glb",
  "kenney_platformer-kit/Models/fence-low-corner"
  "kenney_platformer-kit/Models/fence-low-straight.glb",
  "kenney_platformer-kit/Models/fence-low-straight"
  "kenney_platformer-kit/Models/fence-rope.glb",
  "kenney_platformer-kit/Models/fence-rope"
  "kenney_platformer-kit/Models/fence-straight.glb",
  "kenney_platformer-kit/Models/fence-straight"
  "kenney_platformer-kit/Models/flag.glb", "kenney_platformer-kit/Models/flag"
  "kenney_platformer-kit/Models/flowers-tall.glb",
  "kenney_platformer-kit/Models/flowers-tall"
  "kenney_platformer-kit/Models/flowers.glb",
  "kenney_platformer-kit/Models/flowers"
  "kenney_platformer-kit/Models/grass.glb", "kenney_platformer-kit/Models/grass"
  "kenney_platformer-kit/Models/heart.glb", "kenney_platformer-kit/Models/heart"
  "kenney_platformer-kit/Models/hedge-corner.glb",
  "kenney_platformer-kit/Models/hedge-corner"
  "kenney_platformer-kit/Models/hedge.glb", "kenney_platformer-kit/Models/hedge"
  "kenney_platformer-kit/Models/jewel.glb", "kenney_platformer-kit/Models/jewel"
  "kenney_platformer-kit/Models/key.glb", "kenney_platformer-kit/Models/key"
  "kenney_platformer-kit/Models/ladder-broken.glb",
  "kenney_platformer-kit/Models/ladder-broken"
  "kenney_platformer-kit/Models/ladder-long.glb",
  "kenney_platformer-kit/Models/ladder-long"
  "kenney_platformer-kit/Models/ladder.glb",
  "kenney_platformer-kit/Models/ladder"
  "kenney_platformer-kit/Models/lever.glb", "kenney_platformer-kit/Models/lever"
  "kenney_platformer-kit/Models/lock.glb", "kenney_platformer-kit/Models/lock"
  "kenney_platformer-kit/Models/mushrooms.glb",
  "kenney_platformer-kit/Models/mushrooms"
  "kenney_platformer-kit/Models/pipe.glb", "kenney_platformer-kit/Models/pipe"
  "kenney_platformer-kit/Models/plant.glb", "kenney_platformer-kit/Models/plant"
  "kenney_platformer-kit/Models/platform-fortified.glb",
  "kenney_platformer-kit/Models/platform-fortified"
  "kenney_platformer-kit/Models/platform-overhang.glb",
  "kenney_platformer-kit/Models/platform-overhang"
  "kenney_platformer-kit/Models/platform-ramp.glb",
  "kenney_platformer-kit/Models/platform-ramp"
  "kenney_platformer-kit/Models/platform.glb",
  "kenney_platformer-kit/Models/platform"
  "kenney_platformer-kit/Models/poles.glb", "kenney_platformer-kit/Models/poles"
  "kenney_platformer-kit/Models/rocks.glb", "kenney_platformer-kit/Models/rocks"
  "kenney_platformer-kit/Models/saw.glb", "kenney_platformer-kit/Models/saw"
  "kenney_platformer-kit/Models/sign.glb", "kenney_platformer-kit/Models/sign"
  "kenney_platformer-kit/Models/spike-block-wide.glb",
  "kenney_platformer-kit/Models/spike-block-wide"
  "kenney_platformer-kit/Models/spike-block.glb",
  "kenney_platformer-kit/Models/spike-block"
  "kenney_platformer-kit/Models/spring.glb",
  "kenney_platformer-kit/Models/spring"
  "kenney_platformer-kit/Models/star.glb", "kenney_platformer-kit/Models/star"
  "kenney_platformer-kit/Models/stones.glb",
  "kenney_platformer-kit/Models/stones"
  "kenney_platformer-kit/Models/trap-spikes-large.glb",
  "kenney_platformer-kit/Models/trap-spikes-large"
  "kenney_platformer-kit/Models/trap-spikes.glb",
  "kenney_platformer-kit/Models/trap-spikes"
  "kenney_platformer-kit/Models/tree-pine-small.glb",
  "kenney_platformer-kit/Models/tree-pine-small"
  "kenney_platformer-kit/Models/tree-pine-snow-small.glb",
  "kenney_platformer-kit/Models/tree-pine-snow-small"
  "kenney_platformer-kit/Models/tree-pine-snow.glb",
  "kenney_platformer-kit/Models/tree-pine-snow"
  "kenney_platformer-kit/Models/tree-pine.glb",
  "kenney_platformer-kit/Models/tree-pine"
  "kenney_platformer-kit/Models/tree-snow.glb",
  "kenney_platformer-kit/Models/tree-snow"
  "kenney_platformer-kit/Models/tree.glb", "kenney_platformer-kit/Models/tree"
|]

let private models2 = [|
  "kenney_platformer-kit/Models/character-oobi.glb",
  "kenney_platformer-kit/Models/character-oobi"
  "kenney_platformer-kit/Models/character-oodi.glb",
  "kenney_platformer-kit/Models/character-oodi"
  "kenney_platformer-kit/Models/character-ooli.glb",
  "kenney_platformer-kit/Models/character-ooli"
  "kenney_platformer-kit/Models/character-oopi.glb",
  "kenney_platformer-kit/Models/character-oopi"
  "kenney_platformer-kit/Models/character-oozi.glb",
  "kenney_platformer-kit/Models/character-oozi"
  "kaykit_character_animations/Rig_Medium_MovementBasic.glb",
  "kaykit_character_animations/Rig_Medium_MovementBasic"
|]

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.IncludeCopy(
      "kenney_platformer-kit/License.txt",
      "kenney_platformer-kit/License.txt"
    )

    content.Include("sfx_jump.ogg", "sfx_jump", OggImporter(), soundEffect0())
    content.Include("shaders/Toon.fx", "Toon", EffectImporter(), effect1())
    content.Include("shaders/Snow.fx", "Snow", EffectImporter(), effect1())

    content.Include(
      "Fonts/Monogram-24.spritefont",
      "diagnostics",
      FontDescriptionImporter(),
      fontDescription2()
    )

    content.Include(
      "space_music_pack/slow-travel.wav",
      "space_music_pack/slow-travel",
      WavImporter(),
      song3()
    )

    for src, dst in models1 do
      content.Include(src, dst, FbxImporter(), model0())

    for src, dst in models2 do
      content.Include(src, dst, FbxImporter(), model1())

    content :> IContentCollection
