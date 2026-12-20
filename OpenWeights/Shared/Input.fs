namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Elmish
open Mibo.Input
open OpenWeights.State
open OpenWeights.State.Systems

module Input =

  [<Sealed>]
  type MoveKeyState() =
    member val Left = false with get, set
    member val Right = false with get, set
    member val Up = false with get, set
    member val Down = false with get, set
    member val LeftMouseHeld = false with get, set
    member val LeftCtrlHeld = false with get, set
    member val RightCtrlHeld = false with get, set
    member val LeftShiftHeld = false with get, set
    member val RightShiftHeld = false with get, set

    member this.ResetChordHeld() : bool =
      (this.LeftCtrlHeld || this.RightCtrlHeld)
      && (this.LeftShiftHeld || this.RightShiftHeld)

    member this.SetKey(code: KeyCode, isDown: bool) : bool =
      match code with
      | KeyCode.LeftControl ->
        this.LeftCtrlHeld <- isDown
        false
      | KeyCode.RightControl ->
        this.RightCtrlHeld <- isDown
        false
      | KeyCode.LeftShift ->
        this.LeftShiftHeld <- isDown
        false
      | KeyCode.RightShift ->
        this.RightShiftHeld <- isDown
        false
      | KeyCode.Left
      | KeyCode.A ->
        this.Left <- isDown
        true
      | KeyCode.Right
      | KeyCode.D ->
        this.Right <- isDown
        true
      | KeyCode.Up
      | KeyCode.W ->
        this.Up <- isDown
        true
      | KeyCode.Down
      | KeyCode.S ->
        this.Down <- isDown
        true
      | _ -> false

    member this.Direction() : Vector2 =
      let x = (if this.Right then 1f else 0f) - (if this.Left then 1f else 0f)
      let y = (if this.Down then 1f else 0f) - (if this.Up then 1f else 0f)
      Vector2(x, y)

  let hotkeyFromKey(code: KeyCode) : int voption =
    match code with
    | KeyCode.D1 -> ValueSome 1
    | KeyCode.D2 -> ValueSome 2
    | KeyCode.D3 -> ValueSome 3
    | KeyCode.D4 -> ValueSome 4
    | KeyCode.D5 -> ValueSome 5
    | KeyCode.D6 -> ValueSome 6
    | KeyCode.D7 -> ValueSome 7
    | KeyCode.D8 -> ValueSome 8
    | _ -> ValueNone

  /// Ignores clicks inside the bottom tray + tab bar so HUD clicks don't steer
  /// the hero squad downward.
  let isInArena(screenPos: Vector2) : bool =
    screenPos.Y > 64f && screenPos.Y < UpgradeTray.TabY - 4f

  let subscriptions
    (cell: StateCell)
    (frameCtx: AdaptiveFrameContext)
    : amap<SubId, AdaptiveSub> =
    let input = frameCtx.Context |> GameContext.getService<IInput>
    let moveState = MoveKeyState()

    AMap.ofList [
      SubId.ofString "keyboard",
      AdaptiveSub.ofObservable
        (SubId.ofString "keyboard")
        input.KeyboardDelta
        (fun posting delta ->
          let mutable dirChanged = false

          for code in delta.Released do
            if moveState.SetKey(code, false) then
              dirChanged <- true

          for code in delta.Pressed do
            if moveState.SetKey(code, true) then
              dirChanged <- true
            else
              match code with
              | KeyCode.Space ->
                posting.Post(fun () -> Application.manualStrike cell.Value)
              | KeyCode.Enter ->
                posting.Post(fun () ->
                  Application.requestStageAdvance cell.Value)
              | KeyCode.Tab ->
                posting.Post(fun () -> Application.toggleAutoMode cell.Value)
              | KeyCode.P ->
                posting.Post(fun () ->
                  Application.triggerPrestige cell.Value |> ignore)
              | KeyCode.F5 ->
                posting.Post(fun () ->
                  Application.saveGame cell.Value |> ignore)
              | KeyCode.F9 ->
                posting.Post(fun () ->
                  Application.loadGame cell.Value |> ignore)
              | KeyCode.Q ->
                posting.Post(fun () ->
                  Application.castSkill(PipelineOverdrive, cell.Value)
                  |> ignore)
              | KeyCode.E ->
                posting.Post(fun () ->
                  Application.castSkill(GcCollect, cell.Value) |> ignore)
              | KeyCode.R ->
                posting.Post(fun () ->
                  Application.castSkill(RoslynStorm, cell.Value) |> ignore)
              | KeyCode.F ->
                posting.Post(fun () ->
                  Application.castSkill(ReactiveCascade, cell.Value) |> ignore)
              | KeyCode.X ->
                posting.Post(fun () ->
                  Application.castSkill(CrescentBarrage, cell.Value) |> ignore)
              | KeyCode.C ->
                posting.Post(fun () ->
                  Application.castSkill(DirectIlLance, cell.Value) |> ignore)
              | KeyCode.F1 ->
                posting.Post(fun () ->
                  Application.setTrayTab(GlobalTab, cell.Value))
              | KeyCode.F2 ->
                posting.Post(fun () ->
                  Application.setTrayTab(SquadTab, cell.Value))
              | KeyCode.F3 ->
                posting.Post(fun () ->
                  Application.setTrayTab(AutoTab, cell.Value))
              | KeyCode.M ->
                posting.Post(fun () -> Application.toggleMute cell.Value)
              | KeyCode.Backspace when moveState.ResetChordHeld() ->
                posting.Post(fun () ->
                  Application.resetProgress cell.Value |> ignore)
              | other ->
                hotkeyFromKey other
                |> ValueOption.iter(fun hk ->
                  posting.Post(fun () ->
                    Application.buyHotkeyOnActiveTab(hk, cell.Value)
                    |> ignore))

          if dirChanged then
            let dir = moveState.Direction()

            posting.Post(fun () ->
              Application.setMoveDirection(dir, cell.Value)))

      SubId.ofString "mouse",
      AdaptiveSub.ofObservable
        (SubId.ofString "mouse")
        input.MouseDelta
        (fun posting delta ->
          if delta.Buttons.Pressed |> Array.contains MouseButtonCode.Left then
            moveState.LeftMouseHeld <- true

            if isInArena delta.Position then
              let pos = delta.Position

              posting.Post(fun () ->
                Application.moveToScreenPos(pos, cell.Value)
                Application.manualStrike cell.Value)
            else
              let pos = delta.Position

              posting.Post(fun () ->
                Application.tryBuyUpgradeAtScreenPos(pos, cell.Value)
                |> ignore)

          if delta.Buttons.Released |> Array.contains MouseButtonCode.Left then
            moveState.LeftMouseHeld <- false
          elif
            moveState.LeftMouseHeld
            && delta.PositionDelta.LengthSquared() > 1f
            && isInArena delta.Position
          then
            let pos = delta.Position

            posting.Post(fun () ->
              Application.moveToScreenPos(pos, cell.Value)))
    ]
