module ModelProbe.Content.Builder

open Microsoft.Xna.Framework.Content.Pipeline
open Microsoft.Xna.Framework.Content.Pipeline.Processors
open MonoGame.Framework.Content.Pipeline.Builder

type Builder() =
  inherit ContentBuilder()

  override _.GetContentCollection() =
    let content = ContentCollection()

    // The shared assets live at the repository root. ModelProcessor builds
    // the external colormap as a hashed dependency under the platform's
    // content output, so no explicit colormap_0 entry is needed.
    let models = [|
      "block-grass"
      "block-grass-corner"
      "block-grass-curve"
      "block-grass-hexagon"
      "block-grass-large"
    |]

    for model in models do
      let processor = ModelProcessor()
      processor.DefaultEffect <- MaterialProcessorDefaultEffect.BasicEffect

      content.Include(
        $"kenney_platformer-kit/Models/{model}.glb",
        FbxImporter(),
        processor
      )

    content :> IContentCollection
