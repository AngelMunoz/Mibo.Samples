module OpenWeights.Tests.DomainTests

open Expecto
open Mibo.Adaptive
open OpenWeights.State
open OpenWeights.State.Systems

let tests =
  testList "Economy & Domain" [
    testCase "F# starts unlocked as the lead language" (fun () ->
      let model = Economy.init 0.0<Tokens>

      let unlocked =
        model.UnlockedLanguages
        |> CMap.tryGetValue FSharp
        |> ValueOption.defaultValue false

      Expect.isTrue unlocked "F# must be unlocked at game start")

    testCase
      "tryPurchase returns InsufficientTokens when tokens are short"
      (fun () ->
        let model = Economy.init 5.0<Tokens>
        let outcome = Economy.tryPurchase(LetInline, model)

        match outcome with
        | Error(InsufficientTokens(required, available)) ->
          Expect.isGreaterThan
            (float required)
            (float available)
            "required exceeds available"
        | other -> failtest $"Expected InsufficientTokens, got %A{other}")

    testCase "recruiting C# unlocks hero and stops at max level 1" (fun () ->
      let model = Economy.init 100.0<Tokens>

      let first = Economy.tryPurchase(RecruitCSharp, model)

      match first with
      | Ok events ->
        Expect.contains
          events
          (HeroRecruited CSharp)
          "RecruitCSharp should emit HeroRecruited"
      | Error err -> failtest $"Expected Ok purchase, got %A{err}"

      let second = Economy.tryPurchase(RecruitCSharp, model)

      match second with
      | Error(MaxLevelReached RecruitCSharp) -> ()
      | other -> failtest $"Expected MaxLevelReached, got %A{other}")
  ]
