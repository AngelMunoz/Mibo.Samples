module FPSSample.Content.Builder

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

let private effect1() =
  let p = EffectProcessor()
  p.DebugMode <- EffectProcessorDebugMode.Auto
  p

let private soundEffect2() =
  let p = SoundEffectProcessor()
  p

let private soundEffect3() =
  let p = SoundEffectProcessor()
  p

let private texture4() =
  let p = TextureProcessor()
  p

let private song5() =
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

let private model1() =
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

let private model2() =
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

let private model3() =
  let p = ModelProcessor()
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
  "kenney_blaster-kit/Models/blaster-a.fbx",
  "kenney_blaster-kit/Models/blaster-a"
  "kenney_blaster-kit/Models/blaster-b.fbx",
  "kenney_blaster-kit/Models/blaster-b"
  "kenney_blaster-kit/Models/blaster-c.fbx",
  "kenney_blaster-kit/Models/blaster-c"
  "kenney_blaster-kit/Models/blaster-g.fbx",
  "kenney_blaster-kit/Models/blaster-g"
  "kenney_blaster-kit/Models/blaster-h.fbx",
  "kenney_blaster-kit/Models/blaster-h"
  "kenney_blaster-kit/Models/blaster-i.fbx",
  "kenney_blaster-kit/Models/blaster-i"
  "kenney_blaster-kit/Models/blaster-k.fbx",
  "kenney_blaster-kit/Models/blaster-k"
  "kenney_blaster-kit/Models/blaster-l.fbx",
  "kenney_blaster-kit/Models/blaster-l"
  "kenney_blaster-kit/Models/blaster-m.fbx",
  "kenney_blaster-kit/Models/blaster-m"
  "kenney_blaster-kit/Models/blaster-n.fbx",
  "kenney_blaster-kit/Models/blaster-n"
  "kenney_blaster-kit/Models/blaster-o.fbx",
  "kenney_blaster-kit/Models/blaster-o"
  "kenney_blaster-kit/Models/blaster-q.fbx",
  "kenney_blaster-kit/Models/blaster-q"
  "kenney_blaster-kit/Models/bullet-foam-thick.fbx",
  "kenney_blaster-kit/Models/bullet-foam-thick"
  "kenney_blaster-kit/Models/bullet-foam-tip-thick.fbx",
  "kenney_blaster-kit/Models/bullet-foam-tip-thick"
  "kenney_blaster-kit/Models/bullet-foam-tip.fbx",
  "kenney_blaster-kit/Models/bullet-foam-tip"
  "kenney_blaster-kit/Models/bullet-foam.fbx",
  "kenney_blaster-kit/Models/bullet-foam"
  "kenney_blaster-kit/Models/clip-large.fbx",
  "kenney_blaster-kit/Models/clip-large"
  "kenney_blaster-kit/Models/clip-small.fbx",
  "kenney_blaster-kit/Models/clip-small"
  "kenney_blaster-kit/Models/crate-medium.fbx",
  "kenney_blaster-kit/Models/crate-medium"
  "kenney_blaster-kit/Models/crate-small.fbx",
  "kenney_blaster-kit/Models/crate-small"
  "kenney_blaster-kit/Models/crate-wide.fbx",
  "kenney_blaster-kit/Models/crate-wide"
  "kenney_blaster-kit/Models/grenade-a.fbx",
  "kenney_blaster-kit/Models/grenade-a"
  "kenney_blaster-kit/Models/grenade-b.fbx",
  "kenney_blaster-kit/Models/grenade-b"
  "kenney_blaster-kit/Models/scope-large-a.fbx",
  "kenney_blaster-kit/Models/scope-large-a"
  "kenney_blaster-kit/Models/scope-large-b.fbx",
  "kenney_blaster-kit/Models/scope-large-b"
  "kenney_blaster-kit/Models/scope-small.fbx",
  "kenney_blaster-kit/Models/scope-small"
  "kenney_blaster-kit/Models/silencer-larger.fbx",
  "kenney_blaster-kit/Models/silencer-larger"
  "kenney_blaster-kit/Models/silencer-small.fbx",
  "kenney_blaster-kit/Models/silencer-small"
  "kenney_blaster-kit/Models/smoke.fbx", "kenney_blaster-kit/Models/smoke"
  "kenney_blaster-kit/Models/target-detail.fbx",
  "kenney_blaster-kit/Models/target-detail"
  "kenney_blaster-kit/Models/target-fragment-large.fbx",
  "kenney_blaster-kit/Models/target-fragment-large"
  "kenney_blaster-kit/Models/target-fragment-small.fbx",
  "kenney_blaster-kit/Models/target-fragment-small"
  "kenney_blaster-kit/Models/target-large.fbx",
  "kenney_blaster-kit/Models/target-large"
  "kenney_blaster-kit/Models/target-small.fbx",
  "kenney_blaster-kit/Models/target-small"
  "kenney_platformer-kit/Models/arrow.fbx", "kenney_platformer-kit/Models/arrow"
  "kenney_platformer-kit/Models/arrows.fbx",
  "kenney_platformer-kit/Models/arrows"
  "kenney_platformer-kit/Models/barrel.fbx",
  "kenney_platformer-kit/Models/barrel"
  "kenney_platformer-kit/Models/block-grass-corner-low.fbx",
  "kenney_platformer-kit/Models/block-grass-corner-low"
  "kenney_platformer-kit/Models/block-grass-corner-overhang-low.fbx",
  "kenney_platformer-kit/Models/block-grass-corner-overhang-low"
  "kenney_platformer-kit/Models/block-grass-corner-overhang.fbx",
  "kenney_platformer-kit/Models/block-grass-corner-overhang"
  "kenney_platformer-kit/Models/block-grass-corner.fbx",
  "kenney_platformer-kit/Models/block-grass-corner"
  "kenney_platformer-kit/Models/block-grass-curve-half.fbx",
  "kenney_platformer-kit/Models/block-grass-curve-half"
  "kenney_platformer-kit/Models/block-grass-curve-low.fbx",
  "kenney_platformer-kit/Models/block-grass-curve-low"
  "kenney_platformer-kit/Models/block-grass-curve.fbx",
  "kenney_platformer-kit/Models/block-grass-curve"
  "kenney_platformer-kit/Models/block-grass-edge.fbx",
  "kenney_platformer-kit/Models/block-grass-edge"
  "kenney_platformer-kit/Models/block-grass-hexagon.fbx",
  "kenney_platformer-kit/Models/block-grass-hexagon"
  "kenney_platformer-kit/Models/block-grass-large-slope-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-large-slope-narrow"
  "kenney_platformer-kit/Models/block-grass-large-slope-steep-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-grass-large-slope-steep.fbx",
  "kenney_platformer-kit/Models/block-grass-large-slope-steep"
  "kenney_platformer-kit/Models/block-grass-large-slope.fbx",
  "kenney_platformer-kit/Models/block-grass-large-slope"
  "kenney_platformer-kit/Models/block-grass-large-tall.fbx",
  "kenney_platformer-kit/Models/block-grass-large-tall"
  "kenney_platformer-kit/Models/block-grass-large.fbx",
  "kenney_platformer-kit/Models/block-grass-large"
  "kenney_platformer-kit/Models/block-grass-long.fbx",
  "kenney_platformer-kit/Models/block-grass-long"
  "kenney_platformer-kit/Models/block-grass-low-hexagon.fbx",
  "kenney_platformer-kit/Models/block-grass-low-hexagon"
  "kenney_platformer-kit/Models/block-grass-low-large.fbx",
  "kenney_platformer-kit/Models/block-grass-low-large"
  "kenney_platformer-kit/Models/block-grass-low-long.fbx",
  "kenney_platformer-kit/Models/block-grass-low-long"
  "kenney_platformer-kit/Models/block-grass-low-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-low-narrow"
  "kenney_platformer-kit/Models/block-grass-low.fbx",
  "kenney_platformer-kit/Models/block-grass-low"
  "kenney_platformer-kit/Models/block-grass-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-corner.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-corner"
  "kenney_platformer-kit/Models/block-grass-overhang-edge.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-edge"
  "kenney_platformer-kit/Models/block-grass-overhang-hexagon.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-hexagon"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope-steep"
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large-slope"
  "kenney_platformer-kit/Models/block-grass-overhang-large-tall.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large-tall"
  "kenney_platformer-kit/Models/block-grass-overhang-large.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-large"
  "kenney_platformer-kit/Models/block-grass-overhang-long.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-long"
  "kenney_platformer-kit/Models/block-grass-overhang-low-hexagon.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-low-hexagon"
  "kenney_platformer-kit/Models/block-grass-overhang-low-large.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-low-large"
  "kenney_platformer-kit/Models/block-grass-overhang-low-long.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-low-long"
  "kenney_platformer-kit/Models/block-grass-overhang-low-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-low-narrow"
  "kenney_platformer-kit/Models/block-grass-overhang-low.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-low"
  "kenney_platformer-kit/Models/block-grass-overhang-narrow.fbx",
  "kenney_platformer-kit/Models/block-grass-overhang-narrow"
  "kenney_platformer-kit/Models/block-grass.fbx",
  "kenney_platformer-kit/Models/block-grass"
  "kenney_platformer-kit/Models/block-moving-blue.fbx",
  "kenney_platformer-kit/Models/block-moving-blue"
  "kenney_platformer-kit/Models/block-moving-large.fbx",
  "kenney_platformer-kit/Models/block-moving-large"
  "kenney_platformer-kit/Models/block-moving.fbx",
  "kenney_platformer-kit/Models/block-moving"
  "kenney_platformer-kit/Models/block-snow-corner-low.fbx",
  "kenney_platformer-kit/Models/block-snow-corner-low"
  "kenney_platformer-kit/Models/block-snow-corner-overhang-low.fbx",
  "kenney_platformer-kit/Models/block-snow-corner-overhang-low"
  "kenney_platformer-kit/Models/block-snow-corner-overhang.fbx",
  "kenney_platformer-kit/Models/block-snow-corner-overhang"
  "kenney_platformer-kit/Models/block-snow-corner.fbx",
  "kenney_platformer-kit/Models/block-snow-corner"
  "kenney_platformer-kit/Models/block-snow-curve-half.fbx",
  "kenney_platformer-kit/Models/block-snow-curve-half"
  "kenney_platformer-kit/Models/block-snow-curve-low.fbx",
  "kenney_platformer-kit/Models/block-snow-curve-low"
  "kenney_platformer-kit/Models/block-snow-curve.fbx",
  "kenney_platformer-kit/Models/block-snow-curve"
  "kenney_platformer-kit/Models/block-snow-edge.fbx",
  "kenney_platformer-kit/Models/block-snow-edge"
  "kenney_platformer-kit/Models/block-snow-hexagon.fbx",
  "kenney_platformer-kit/Models/block-snow-hexagon"
  "kenney_platformer-kit/Models/block-snow-large-slope-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-large-slope-narrow"
  "kenney_platformer-kit/Models/block-snow-large-slope-steep-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-snow-large-slope-steep.fbx",
  "kenney_platformer-kit/Models/block-snow-large-slope-steep"
  "kenney_platformer-kit/Models/block-snow-large-slope.fbx",
  "kenney_platformer-kit/Models/block-snow-large-slope"
  "kenney_platformer-kit/Models/block-snow-large-tall.fbx",
  "kenney_platformer-kit/Models/block-snow-large-tall"
  "kenney_platformer-kit/Models/block-snow-large.fbx",
  "kenney_platformer-kit/Models/block-snow-large"
  "kenney_platformer-kit/Models/block-snow-long.fbx",
  "kenney_platformer-kit/Models/block-snow-long"
  "kenney_platformer-kit/Models/block-snow-low-hexagon.fbx",
  "kenney_platformer-kit/Models/block-snow-low-hexagon"
  "kenney_platformer-kit/Models/block-snow-low-large.fbx",
  "kenney_platformer-kit/Models/block-snow-low-large"
  "kenney_platformer-kit/Models/block-snow-low-long.fbx",
  "kenney_platformer-kit/Models/block-snow-low-long"
  "kenney_platformer-kit/Models/block-snow-low-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-low-narrow"
  "kenney_platformer-kit/Models/block-snow-low.fbx",
  "kenney_platformer-kit/Models/block-snow-low"
  "kenney_platformer-kit/Models/block-snow-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-corner.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-corner"
  "kenney_platformer-kit/Models/block-snow-overhang-edge.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-edge"
  "kenney_platformer-kit/Models/block-snow-overhang-hexagon.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-hexagon"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope-steep"
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large-slope"
  "kenney_platformer-kit/Models/block-snow-overhang-large-tall.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large-tall"
  "kenney_platformer-kit/Models/block-snow-overhang-large.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-large"
  "kenney_platformer-kit/Models/block-snow-overhang-long.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-long"
  "kenney_platformer-kit/Models/block-snow-overhang-low-hexagon.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-low-hexagon"
  "kenney_platformer-kit/Models/block-snow-overhang-low-large.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-low-large"
  "kenney_platformer-kit/Models/block-snow-overhang-low-long.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-low-long"
  "kenney_platformer-kit/Models/block-snow-overhang-low-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-low-narrow"
  "kenney_platformer-kit/Models/block-snow-overhang-low.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-low"
  "kenney_platformer-kit/Models/block-snow-overhang-narrow.fbx",
  "kenney_platformer-kit/Models/block-snow-overhang-narrow"
  "kenney_platformer-kit/Models/block-snow.fbx",
  "kenney_platformer-kit/Models/block-snow"
  "kenney_platformer-kit/Models/bomb.fbx", "kenney_platformer-kit/Models/bomb"
  "kenney_platformer-kit/Models/brick.fbx", "kenney_platformer-kit/Models/brick"
  "kenney_platformer-kit/Models/button-round.fbx",
  "kenney_platformer-kit/Models/button-round"
  "kenney_platformer-kit/Models/button-square.fbx",
  "kenney_platformer-kit/Models/button-square"
  "kenney_platformer-kit/Models/chest.fbx", "kenney_platformer-kit/Models/chest"
  "kenney_platformer-kit/Models/coin-bronze.fbx",
  "kenney_platformer-kit/Models/coin-bronze"
  "kenney_platformer-kit/Models/coin-gold.fbx",
  "kenney_platformer-kit/Models/coin-gold"
  "kenney_platformer-kit/Models/coin-silver.fbx",
  "kenney_platformer-kit/Models/coin-silver"
  "kenney_platformer-kit/Models/conveyor-belt.fbx",
  "kenney_platformer-kit/Models/conveyor-belt"
  "kenney_platformer-kit/Models/crate-item-strong.fbx",
  "kenney_platformer-kit/Models/crate-item-strong"
  "kenney_platformer-kit/Models/crate-item.fbx",
  "kenney_platformer-kit/Models/crate-item"
  "kenney_platformer-kit/Models/crate-strong.fbx",
  "kenney_platformer-kit/Models/crate-strong"
  "kenney_platformer-kit/Models/crate.fbx", "kenney_platformer-kit/Models/crate"
  "kenney_platformer-kit/Models/door-large-open.fbx",
  "kenney_platformer-kit/Models/door-large-open"
  "kenney_platformer-kit/Models/door-open.fbx",
  "kenney_platformer-kit/Models/door-open"
  "kenney_platformer-kit/Models/door-rotate-large.fbx",
  "kenney_platformer-kit/Models/door-rotate-large"
  "kenney_platformer-kit/Models/door-rotate.fbx",
  "kenney_platformer-kit/Models/door-rotate"
  "kenney_platformer-kit/Models/fence-broken.fbx",
  "kenney_platformer-kit/Models/fence-broken"
  "kenney_platformer-kit/Models/fence-corner-curved.fbx",
  "kenney_platformer-kit/Models/fence-corner-curved"
  "kenney_platformer-kit/Models/fence-corner.fbx",
  "kenney_platformer-kit/Models/fence-corner"
  "kenney_platformer-kit/Models/fence-low-broken.fbx",
  "kenney_platformer-kit/Models/fence-low-broken"
  "kenney_platformer-kit/Models/fence-low-corner-curved.fbx",
  "kenney_platformer-kit/Models/fence-low-corner-curved"
  "kenney_platformer-kit/Models/fence-low-corner.fbx",
  "kenney_platformer-kit/Models/fence-low-corner"
  "kenney_platformer-kit/Models/fence-low-straight.fbx",
  "kenney_platformer-kit/Models/fence-low-straight"
  "kenney_platformer-kit/Models/fence-rope.fbx",
  "kenney_platformer-kit/Models/fence-rope"
  "kenney_platformer-kit/Models/fence-straight.fbx",
  "kenney_platformer-kit/Models/fence-straight"
  "kenney_platformer-kit/Models/flag.fbx", "kenney_platformer-kit/Models/flag"
  "kenney_platformer-kit/Models/flowers-tall.fbx",
  "kenney_platformer-kit/Models/flowers-tall"
  "kenney_platformer-kit/Models/flowers.fbx",
  "kenney_platformer-kit/Models/flowers"
  "kenney_platformer-kit/Models/grass.fbx", "kenney_platformer-kit/Models/grass"
  "kenney_platformer-kit/Models/heart.fbx", "kenney_platformer-kit/Models/heart"
  "kenney_platformer-kit/Models/hedge-corner.fbx",
  "kenney_platformer-kit/Models/hedge-corner"
  "kenney_platformer-kit/Models/hedge.fbx", "kenney_platformer-kit/Models/hedge"
  "kenney_platformer-kit/Models/jewel.fbx", "kenney_platformer-kit/Models/jewel"
  "kenney_platformer-kit/Models/key.fbx", "kenney_platformer-kit/Models/key"
  "kenney_platformer-kit/Models/ladder-broken.fbx",
  "kenney_platformer-kit/Models/ladder-broken"
  "kenney_platformer-kit/Models/ladder-long.fbx",
  "kenney_platformer-kit/Models/ladder-long"
  "kenney_platformer-kit/Models/ladder.fbx",
  "kenney_platformer-kit/Models/ladder"
  "kenney_platformer-kit/Models/lever.fbx", "kenney_platformer-kit/Models/lever"
  "kenney_platformer-kit/Models/lock.fbx", "kenney_platformer-kit/Models/lock"
  "kenney_platformer-kit/Models/mushrooms.fbx",
  "kenney_platformer-kit/Models/mushrooms"
  "kenney_platformer-kit/Models/pipe.fbx", "kenney_platformer-kit/Models/pipe"
  "kenney_platformer-kit/Models/plant.fbx", "kenney_platformer-kit/Models/plant"
  "kenney_platformer-kit/Models/platform-fortified.fbx",
  "kenney_platformer-kit/Models/platform-fortified"
  "kenney_platformer-kit/Models/platform-overhang.fbx",
  "kenney_platformer-kit/Models/platform-overhang"
  "kenney_platformer-kit/Models/platform-ramp.fbx",
  "kenney_platformer-kit/Models/platform-ramp"
  "kenney_platformer-kit/Models/platform.fbx",
  "kenney_platformer-kit/Models/platform"
  "kenney_platformer-kit/Models/poles.fbx", "kenney_platformer-kit/Models/poles"
  "kenney_platformer-kit/Models/rocks.fbx", "kenney_platformer-kit/Models/rocks"
  "kenney_platformer-kit/Models/saw.fbx", "kenney_platformer-kit/Models/saw"
  "kenney_platformer-kit/Models/sign.fbx", "kenney_platformer-kit/Models/sign"
  "kenney_platformer-kit/Models/spike-block-wide.fbx",
  "kenney_platformer-kit/Models/spike-block-wide"
  "kenney_platformer-kit/Models/spike-block.fbx",
  "kenney_platformer-kit/Models/spike-block"
  "kenney_platformer-kit/Models/spring.fbx",
  "kenney_platformer-kit/Models/spring"
  "kenney_platformer-kit/Models/star.fbx", "kenney_platformer-kit/Models/star"
  "kenney_platformer-kit/Models/stones.fbx",
  "kenney_platformer-kit/Models/stones"
  "kenney_platformer-kit/Models/trap-spikes-large.fbx",
  "kenney_platformer-kit/Models/trap-spikes-large"
  "kenney_platformer-kit/Models/trap-spikes.fbx",
  "kenney_platformer-kit/Models/trap-spikes"
  "kenney_platformer-kit/Models/tree-pine-small.fbx",
  "kenney_platformer-kit/Models/tree-pine-small"
  "kenney_platformer-kit/Models/tree-pine-snow-small.fbx",
  "kenney_platformer-kit/Models/tree-pine-snow-small"
  "kenney_platformer-kit/Models/tree-pine-snow.fbx",
  "kenney_platformer-kit/Models/tree-pine-snow"
  "kenney_platformer-kit/Models/tree-pine.fbx",
  "kenney_platformer-kit/Models/tree-pine"
  "kenney_platformer-kit/Models/tree-snow.fbx",
  "kenney_platformer-kit/Models/tree-snow"
  "kenney_platformer-kit/Models/tree.fbx", "kenney_platformer-kit/Models/tree"
|]

let private models2 = [|
  "kenney_blaster-kit/Models/blaster-d.fbx",
  "kenney_blaster-kit/Models/blaster-d"
  "kenney_blaster-kit/Models/blaster-e.fbx",
  "kenney_blaster-kit/Models/blaster-e"
  "kenney_blaster-kit/Models/blaster-f.fbx",
  "kenney_blaster-kit/Models/blaster-f"
  "kenney_blaster-kit/Models/blaster-j.fbx",
  "kenney_blaster-kit/Models/blaster-j"
  "kenney_blaster-kit/Models/blaster-p.fbx",
  "kenney_blaster-kit/Models/blaster-p"
  "kenney_blaster-kit/Models/blaster-r.fbx",
  "kenney_blaster-kit/Models/blaster-r"
|]

let private models3 = [|
  "kenney_platformer-kit/Models/character-oobi.glb",
  "kenney_platformer-kit/Models/character-oobi"
  "kenney_platformer-kit/Models/character-oodi.glb",
  "kenney_platformer-kit/Models/character-oodi"
  "kenney_platformer-kit/Models/character-ooli.glb",
  "kenney_platformer-kit/Models/character-ooli"
  "kenney_platformer-kit/Models/character-oopi.glb",
  "kenney_platformer-kit/Models/character-oopi"
|]

let private models4 = [|
  "kenney_platformer-kit/Models/character-oozi.glb",
  "kenney_platformer-kit/Models/character-oozi"
|]

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "Fonts/Monogram.spritefont",
      "diagnostics",
      FontDescriptionImporter(),
      fontDescription0()
    )

    content.Include("shaders/Skybox.fx", "Skybox", EffectImporter(), effect1())

    content.Include(
      "shaders/Grayscale.fx",
      "Grayscale",
      EffectImporter(),
      effect1()
    )

    content.Include("shaders/Fog.fx", "Fog", EffectImporter(), effect1())

    content.Include(
      "gun_sounds/7.62x39/762x39 Single MP3.mp3",
      "gun_sounds/7.62x39/762x39 Single MP3",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/7.62x39/762x39 Double Tap MP3.mp3",
      "gun_sounds/7.62x39/762x39 Double Tap MP3",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/7.62x39/762x39 Burst MP3.mp3",
      "gun_sounds/7.62x39/762x39 Burst MP3",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/7.62x39/762x39 Spray MP3.mp3",
      "gun_sounds/7.62x39/762x39 Spray MP3",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/reloads/reload-fast.mp3",
      "gun_sounds/reloads/reload-fast",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/reloads/reload-rifle.mp3",
      "gun_sounds/reloads/reload-rifle",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "gun_sounds/reloads/reload-heavy.mp3",
      "gun_sounds/reloads/reload-heavy",
      Mp3Importer(),
      soundEffect2()
    )

    content.Include(
      "horror_sfx/Bite.wav",
      "horror_sfx/Bite",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Child laugh.wav",
      "horror_sfx/Child laugh",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Footsteps_ running.wav",
      "horror_sfx/Footsteps_ running",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Footsteps_walking.wav",
      "horror_sfx/Footsteps_walking",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Gasp_3.wav",
      "horror_sfx/Gasp_3",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Injured.wav",
      "horror_sfx/Injured",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Robotic_bass.wav",
      "horror_sfx/Robotic_bass",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/robotic_groan_3.wav",
      "horror_sfx/robotic_groan_3",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/robotic_hiss.wav",
      "horror_sfx/robotic_hiss",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Scream_Robotic.wav",
      "horror_sfx/Scream_Robotic",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Breathing_fast.wav",
      "horror_sfx/Breathing_fast",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "horror_sfx/Laugh_spooky_4.wav",
      "horror_sfx/Laugh_spooky_4",
      WavImporter(),
      soundEffect3()
    )

    content.Include(
      "prerendered-spaceships/laser1.png",
      "prerendered-spaceships/laser1",
      TextureImporter(),
      texture4()
    )

    content.Include(
      "space_music_pack/battle.wav",
      "space_music_pack/battle",
      WavImporter(),
      song5()
    )

    for src, dst in models1 do
      content.Include(src, dst, FbxImporter(), model0())

    for src, dst in models2 do
      content.Include(src, dst, OpenAssetImporter(), model1())

    for src, dst in models3 do
      content.Include(src, dst, FbxImporter(), model2())

    for src, dst in models4 do
      content.Include(src, dst, FbxImporter(), model3())

    content :> IContentCollection
