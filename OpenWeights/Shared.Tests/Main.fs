module OpenWeights.Tests.Main

open Expecto

[<Tests>]
let allTests =
  testList "OpenWeights" [
    DomainTests.tests
    StageLayoutTests.tests
    ApplicationTests.tests
  ]

[<EntryPoint>]
let main argv =
  Tests.runTestsInAssemblyWithCLIArgs [] argv
