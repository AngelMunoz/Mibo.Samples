module OpenWeights.Content.Program

open OpenWeights.Content.Builder

[<EntryPoint>]
let main argv =
  if argv.Length = 0 then
    eprintfn "OpenWeights.Content builds one platform per invocation."
    eprintfn "Pass builder arguments such as:"
    eprintfn "  build -p <platform> -s <assets> -o <output> -i <intermediate>"
    -1
  else
    let builder = Builder()
    builder.Run argv |> ignore

    if builder.FailedToBuild > 0u then -1 else 0
