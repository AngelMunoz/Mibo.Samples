module PingPong.Content.Builder

open Microsoft.Xna.Framework
open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Audio
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

let private song0() =
  let p = SongProcessor()
  p

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    content.Include(
      "space_music_pack/menu.wav",
      "space_music_pack/menu",
      WavImporter(),
      song0()
    )

    content :> IContentCollection
