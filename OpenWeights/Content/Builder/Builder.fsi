module OpenWeights.Content.Builder

open MonoGame.Framework.Content.Pipeline.Builder

type Builder =
  inherit ContentBuilder
  new: unit -> Builder
  override GetContentCollection: unit -> IContentCollection
