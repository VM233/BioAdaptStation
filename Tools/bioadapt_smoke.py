import argparse
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]


def call(tool_name, allow_failure=False, **parameters):
    args = ["unity", "--json", "--no-banner", "command", "--project-path", str(ROOT), tool_name]
    if parameters:
        args.append("--")
        for name, value in parameters.items():
            args.extend(["--" + name, json.dumps(value, ensure_ascii=False) if isinstance(value, (dict, list)) else str(value).lower() if isinstance(value, bool) else str(value)])
    result = subprocess.run(args, capture_output=True, text=True, encoding="utf-8", timeout=45)
    payload = json.loads(result.stdout)
    if not payload.get("success"):
        raise RuntimeError(payload)
    response = payload["data"]["result"]
    if not allow_failure and isinstance(response, dict) and (response.get("success") is False or response.get("Success") is False):
        raise RuntimeError(response)
    return response


def evaluate(code):
    response = call("eval", code=code, timeout=15000)
    if not response.get("success"):
        raise RuntimeError(response)
    return response["result"]


def game_state():
    return evaluate('var g = UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); return new { level = g.Snapshot.LevelNumber, moves = g.Snapshot.Moves, adapted = g.Snapshot.AdaptedCount, row = g.Selection.Row, column = g.Selection.Column, direction = (int)g.SelectionDirection, busy = g.IsBusy, status = g.Snapshot.Status.ToString() };')


def settle():
    until = time.monotonic() + 20
    while time.monotonic() < until:
        state = game_state()
        if not state["busy"]:
            return state
        time.sleep(.15)
    raise TimeoutError("Board did not settle")


def wait_for_play(evidence):
    until = time.monotonic() + 30
    retries = 0
    while time.monotonic() < until:
        try:
            state = call("vm_editor_state")
        except RuntimeError:
            retries += 1
            time.sleep(.3)
            continue
        if state["isPlaying"] and not state["isChangingPlayMode"]:
            evidence["editor_ready_retries"] = retries
            return
        time.sleep(.3)
    raise TimeoutError("Editor did not reach stable Play Mode")


def stop_editor():
    until = time.monotonic() + 30
    while time.monotonic() < until:
        try:
            state = call("vm_editor_state")
            if not state["isPlaying"] and not state["isChangingPlayMode"]:
                return
            if state["isPlaying"] and not state["isChangingPlayMode"]:
                call("editor_stop")
        except RuntimeError:
            pass
        time.sleep(.3)
    raise TimeoutError("Editor did not return to Edit Mode")


def main():
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--build", action="store_true")
    mode.add_argument("--build-status", action="store_true")
    args = parser.parse_args()
    output = ROOT / "Logs/BioAdaptAcceptance"
    output.mkdir(parents=True, exist_ok=True)
    if args.build_status:
        receipt = json.loads((output / "build-start.json").read_text(encoding="utf-8"))
        result = call(receipt["polling"]["command"], allow_failure=True, **receipt["polling"]["arguments"])
        (output / "build-results.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
        print(json.dumps({name: result.get(name) for name in ("jobId", "jobType", "status", "error")}, ensure_ascii=False))
        if result.get("status") in ("failed", "cancelled"):
            raise SystemExit(1)
        return
    if args.build:
        config = {"target": "StandaloneWindows64", "outputPath": str(ROOT / "Builds/BioAdaptStation/BioAdaptStation.exe"), "developmentBuild": False, "scenes": ["Assets/Scenes/Main.unity"], "overwrite": False, "run": True, "playerArguments": ["-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720"], "playerLogPath": str(output / "Player.log"), "runSeconds": 30, "windowWaitMs": 15000, "terminateAfter": True, "captureWindow": True, "screenshotPath": str(output / "player-window.png"), "expectedProjectPath": str(ROOT)}
        result = call("vm_automation_call", command="vm_auto_build_start", arguments_json=config)
        (output / "build-start.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
        print(json.dumps({"accepted": result.get("ok"), "jobId": result.get("result", {}).get("jobId"), "status": result.get("result", {}).get("status")}, ensure_ascii=False))
        return
    evidence = {"success": False}
    pointer_fixture = None
    keyboard_fixture = None
    try:
        call("editor_play")
        wait_for_play(evidence)
        keyboard_fixture = evaluate('var currentId = UnityEngine.InputSystem.Keyboard.current == null ? -1 : UnityEngine.InputSystem.Keyboard.current.deviceId; var enabled = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().Where(d => d.enabled).ToArray(); var ids = enabled.Select(d => d.deviceId).ToArray(); var runInBackground = UnityEngine.Application.runInBackground; UnityEngine.Application.runInBackground = true; foreach (var device in enabled) UnityEngine.InputSystem.InputSystem.DisableDevice(device); var synthetic = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("BioAdaptCliSmokeKeyboard"); synthetic.MakeCurrent(); return new { originalIds = ids, originalCurrentId = currentId, syntheticId = synthetic.deviceId, originalRunInBackground = runInBackground };')
        evidence["keyboard_fixture"] = "Native Input System events on an isolated test keyboard"
        evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Configure(g,"BioAdaptStation.Acceptance.Campaign"); g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>().StartGame(false); return true;')
        evidence["onboarding"] = evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var s=g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>(); var t=g.GetComponentInChildren<BioAdaptStation.Presentation.StationTutorial>(true); var count=t.PageCount; var visible=s.IsTutorialVisible; while(s.IsTutorialVisible) t.NextPage(); return new { displayed=visible, pages=count, pausedAfter=g.IsPaused };')
        assert evidence["onboarding"]["displayed"] and evidence["onboarding"]["pages"] == 4
        evidence["initial"] = game_state()
        call("simulate_key", key="Space", action="press")
        evidence["rotated"] = game_state()
        assert evidence["rotated"]["direction"] != evidence["initial"]["direction"]
        assert evidence["rotated"]["moves"] == 0
        call("simulate_key", key="Enter", action="press")
        evidence["after_enter"] = settle()
        assert evidence["after_enter"]["moves"] == 1
        assert evidence["after_enter"]["adapted"] == 3
        call("simulate_key", key="W", action="press")
        evidence["after_w"] = game_state()
        assert evidence["after_w"]["row"] == evidence["after_enter"]["row"] - 1
        assert evidence["after_w"]["moves"] == 1
        pointer_fixture = evaluate('var mice = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().Where(d => d.enabled).ToArray(); var ids = mice.Select(d => d.deviceId).ToArray(); foreach (var mouse in mice) UnityEngine.InputSystem.InputSystem.DisableDevice(mouse); var synthetic = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("BioAdaptCliSmoke"); return new { originalIds = ids, syntheticId = synthetic.deviceId };')
        evidence["pointer_fixture"] = "Native Input System events on an isolated test mouse"
        positions = evaluate('var g = UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var grid = g.BoardView.Grid; var camera = UnityEngine.Camera.main; var a = UnityEngine.RectTransformUtility.WorldToScreenPoint(camera, grid.TransformPoint(g.BoardView.Position(new BioAdaptStation.Domain.CellPosition(0, 0)))); var b = UnityEngine.RectTransformUtility.WorldToScreenPoint(camera, grid.TransformPoint(g.BoardView.Position(new BioAdaptStation.Domain.CellPosition(0, 1)))); return new { ax = a.x, ay = a.y, bx = b.x, by = b.y };')
        call("simulate_pointer", x=positions["ax"], y=positions["ay"], action="down")
        time.sleep(.2)
        call("simulate_pointer", x=positions["bx"], y=positions["by"], action="move")
        time.sleep(.2)
        call("simulate_pointer", x=positions["bx"], y=positions["by"], action="up")
        evidence["after_native_drag"] = settle()
        assert evidence["after_native_drag"]["moves"] == 2
        call("screenshot", view="game", output=str(output / "cli-gameview.png"), width=1920, height=1080)
        ui_output = ROOT / "Logs/UIRefinement"
        ui_output.mkdir(parents=True, exist_ok=True)
        button = evaluate('var c=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>().GetComponentInChildren<UnityEngine.Canvas>(); var t=c.transform.Find("Station Interface/Toolbar/Settings"); var p=UnityEngine.RectTransformUtility.WorldToScreenPoint(UnityEngine.Camera.main,t.position); return new { x=p.x,y=p.y };')
        call("simulate_pointer", x=button["x"], y=button["y"], action="down")
        time.sleep(.15)
        evidence["native_button_press"] = evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var b=g.GetComponentInChildren<UnityEngine.Canvas>().transform.Find("Station Interface/Toolbar/Settings"); var v=b.GetComponent<BioAdaptStation.Presentation.ElasticButtonFeedback>().Visual; return new { visualScaleY=v.localScale.y, hitScaleY=b.localScale.y };')
        assert evidence["native_button_press"]["visualScaleY"] < .82
        assert evidence["native_button_press"]["hitScaleY"] == 1
        call("screenshot", view="game", output=str(ui_output / "native-settings-pressed.png"), width=1920, height=1080)
        call("simulate_pointer", x=button["x"], y=button["y"], action="up")
        evidence["native_settings_open"] = evaluate('var s=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>(); return s.IsSettingsVisible && s.GetComponent<BioAdaptStation.Runtime.GameController>().IsPaused;')
        assert evidence["native_settings_open"]
        close = evaluate('var c=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>().GetComponentInChildren<UnityEngine.Canvas>(); var t=c.transform.Find("Station Interface/Settings Screen/Panel/Close Settings"); var p=UnityEngine.RectTransformUtility.WorldToScreenPoint(UnityEngine.Camera.main,t.position); return new { x=p.x,y=p.y };')
        call("simulate_pointer", x=close["x"], y=close["y"], action="down")
        call("simulate_pointer", x=close["x"], y=close["y"], action="up")
        evidence["native_settings_closed"] = evaluate('var s=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>(); return !s.IsSettingsVisible && !s.GetComponent<BioAdaptStation.Runtime.GameController>().IsPaused;')
        assert evidence["native_settings_closed"]
        assert game_state()["moves"] == 2
        evidence["success"] = True
    finally:
        try:
            if pointer_fixture:
                ids = ",".join(str(value) for value in pointer_fixture["originalIds"])
                evaluate('var synthetic = UnityEngine.InputSystem.InputSystem.GetDeviceById(' + str(pointer_fixture["syntheticId"]) + '); if (synthetic != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(synthetic); foreach (var id in new int[] {' + ids + '}) { var device = UnityEngine.InputSystem.InputSystem.GetDeviceById(id); if (device != null) UnityEngine.InputSystem.InputSystem.EnableDevice(device); } return true;')
        finally:
            try:
                if keyboard_fixture:
                    ids = ",".join(str(value) for value in keyboard_fixture["originalIds"])
                    previous_background = str(keyboard_fixture["originalRunInBackground"]).lower()
                    evaluate('var synthetic = UnityEngine.InputSystem.InputSystem.GetDeviceById(' + str(keyboard_fixture["syntheticId"]) + '); if (synthetic != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(synthetic); foreach (var id in new int[] {' + ids + '}) { var device = UnityEngine.InputSystem.InputSystem.GetDeviceById(id); if (device != null) UnityEngine.InputSystem.InputSystem.EnableDevice(device); } var original = UnityEngine.InputSystem.InputSystem.GetDeviceById(' + str(keyboard_fixture["originalCurrentId"]) + ') as UnityEngine.InputSystem.Keyboard; if (original != null) original.MakeCurrent(); UnityEngine.Application.runInBackground = ' + previous_background + '; return true;')
            finally:
                (output / "native-input-results.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")
                stop_editor()
    print(json.dumps(evidence, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
