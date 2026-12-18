module ModelProbe.Content.Program

open ModelProbe.Content.Builder

[<EntryPoint>]
let main argv =
  // This project is shared by every ModelProbe client, so there is no
  // meaningful default platform. BuildContent.targets always passes
  // "build -p $(MonoGamePlatform) ..."; direct runs must do the same.
  if argv.Length = 0 then
    eprintfn "ModelProbe.Content builds one platform per invocation."
    eprintfn "Pass builder arguments, for example:"

    eprintfn
      "  build -p WindowsDX12 -s ../../assets -o ../MonoDX12/bin/Debug/net11.0-windows -i ../MonoDX12/obj/Debug/net11.0-windows"

    -1
  else
    let builder = Builder()
    builder.Run argv |> ignore

    if builder.FailedToBuild > 0u then -1 else 0
