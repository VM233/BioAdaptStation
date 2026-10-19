import base64
import json
import time

from bioadapt_layout_acceptance import VIEW
from bioadapt_smoke import ROOT, call, evaluate, settle, stop_editor, wait_for_play


OUTPUT = ROOT / "Logs/OctoberEditorAcceptance"
SLOT = "BioAdaptStation.OctoberAcceptance.Campaign"
HOST = "var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var s=g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>(); var c=g.GetComponentInChildren<UnityEngine.Canvas>(); "


def capture(name, width=1280, height=720):
    result = call("capture_game_view", source="screen", width=width, height=height)
    assert (result["width"], result["height"]) == (width, height)
    (OUTPUT / (name + ".png")).write_bytes(base64.b64decode(result["base64"]))


def key(name):
    call("simulate_key", key=name, action="press")
    time.sleep(.4)


def click(path):
    point = evaluate(HOST + '''var t=c.transform.Find("Station Interface/''' + path + '''");
var p=UnityEngine.RectTransformUtility.WorldToScreenPoint(c.worldCamera,t.position);
var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=p};
var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
return new {x=p.x,y=p.y,hit=hits.Count>0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==t.GetComponent<UnityEngine.UI.Button>()};''')
    assert point["hit"], path
    call("simulate_pointer", x=point["x"], y=point["y"], action="down")
    time.sleep(.06)
    call("simulate_pointer", x=point["x"], y=point["y"], action="up")
    time.sleep(.4)


def state():
    return evaluate(HOST + '''var p=g.GetComponentInChildren<BioAdaptStation.Presentation.StationIllustrationSequence>();
return new {home=s.IsHomeVisible,story=s.IsCinematicVisible,page=p==null?-1:p.PageIndex,tutorial=s.IsTutorialVisible,paused=g.IsPaused,moves=g.Snapshot.Moves,
pageElapsed=p==null?0:UnityEngine.Time.unscaledTime-(float)typeof(BioAdaptStation.Presentation.StationIllustrationSequence).GetField("entered",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(p),
status=g.Snapshot.Status.ToString(),failure=g.Snapshot.Failure.ToString()};''')


def wait_for_story_skip(page):
    current = state()
    assert current["story"] and current["page"] == page, current
    time.sleep(max(0, 1.65 - current["pageElapsed"]))


def create_viewports():
    return evaluate(VIEW + '''var original=(int)viewType.GetProperty("selectedSizeIndex",flags).GetValue(view);
var initial=(int)groupClass.GetMethod("GetTotalCount",flags).Invoke(group,null);
var sizeType=assembly.GetType("UnityEditor.GameViewSize");var fixedType=assembly.GetType("UnityEditor.GameViewSizeType");
var constructor=sizeType.GetConstructor(flags,null,new[]{fixedType,typeof(int),typeof(int),typeof(string)},null);
foreach(var dimensions in new[]{new[]{1280,720},new[]{1440,1080},new[]{2560,1080}}) {
var size=constructor.Invoke(new object[]{System.Enum.Parse(fixedType,"FixedResolution"),dimensions[0],dimensions[1],"BioAdapt October Acceptance"});
groupClass.GetMethod("AddCustomSize",flags).Invoke(group,new[]{size});}
return new {original,initial,originalRunInBackground=UnityEngine.Application.runInBackground};''')


def restore_viewports(fixture):
    return evaluate(VIEW + f'''var count=(int)groupClass.GetMethod("GetTotalCount",flags).Invoke(group,null);
if(count!={fixture['initial'] + 3}) throw new System.InvalidOperationException("The temporary Game View list changed; preserve it for manual resolution.");
viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture['original']});
for(int i={fixture['initial'] + 2};i>={fixture['initial']};i--) groupClass.GetMethod("RemoveCustomSize",flags).Invoke(group,new object[]{{i}});
view.Repaint();return true;''')


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    if call("vm_editor_state")["isPlaying"]:
        raise RuntimeError("Start editor acceptance in Edit Mode.")
    fixture = create_viewports()
    (OUTPUT / "native-fixture.json").write_text(json.dumps(fixture, indent=2), encoding="utf-8")
    receipt = {"success": False, "nativeInput": True, "captures": [], "viewports": []}
    devices = None
    try:
        call("editor_play")
        wait_for_play(receipt)
        evaluate(HOST + 'UnityEngine.Application.runInBackground=true; g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Configure(g,"' + SLOT + '"); g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Clear(); return true;')
        evaluate(VIEW + f'viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture["initial"]}); view.Repaint(); return true;')
        devices = evaluate('''var ids=UnityEngine.InputSystem.InputSystem.devices.Where(d=>d.enabled && (d is UnityEngine.InputSystem.Keyboard || d is UnityEngine.InputSystem.Mouse)).Select(d=>d.deviceId).ToArray();
foreach(var id in ids) UnityEngine.InputSystem.InputSystem.DisableDevice(UnityEngine.InputSystem.InputSystem.GetDeviceById(id));
var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("OctoberAcceptanceKeyboard");keyboard.MakeCurrent();
var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("OctoberAcceptanceMouse");mouse.MakeCurrent();
return new {ids,keyboard=keyboard.deviceId,mouse=mouse.deviceId};''')
        time.sleep(.5)
        capture("final-home-prompt")
        key("Space"); capture("final-home-menu")
        click("Home Screen/Home Composition/Work Menu/New Work")
        assert state()["page"] == 0
        key("A")
        assert state()["page"] == 0
        wait_for_story_skip(0); key("A")
        assert state()["page"] == 1; capture("final-opening-2")
        wait_for_story_skip(1); key("B")
        assert state()["page"] == 2; capture("final-opening-3")
        time.sleep(3.1)
        assert state()["tutorial"] and state()["moves"] == 0
        for index in range(4):
            capture("final-intro-guide-" + str(index + 1))
            click("Tutorial Screen/Panel/Next Page")
        assert not state()["paused"] and state()["moves"] == 0
        click("Toolbar/Tutorial")
        topics = []
        for index in range(8):
            topics.append(evaluate(HOST + 'return g.GetComponentInChildren<BioAdaptStation.Presentation.StationTutorial>().CurrentTopic.ToString();'))
            capture("final-tutorial-" + str(index + 1))
            click("Tutorial Screen/Panel/Next Page")
        assert topics == ["Movement", "Exchange", "Adaptation", "Mission", "Squid", "Family", "Spore", "Influx"]
        receipt["tutorialTopics"] = topics
        print("Native menu, timed opening and all tutorial pages passed", flush=True)

        evaluate(HOST + 'g.SetSelection(new BioAdaptStation.Domain.CellPosition(0,0)); return true;')
        for index in range(8):
            key("Enter"); settle(); assert state()["moves"] == index + 1
        assert state()["failure"] == "MoveLimit"
        time.sleep(.4); capture("final-move-limit-failure")
        click("Temporary Results/Result Card/Action Button")
        assert state()["moves"] == 0 and state()["status"] == "Playing"

        evaluate(HOST + 'g.GetComponent<BioAdaptStation.Presentation.StationOnboarding>().AutomaticallyShow=false; g.StartLevel(3); return true;')
        evaluate(HOST + 'return g.TrySwap(new BioAdaptStation.Domain.CellPosition(3,1),new BioAdaptStation.Domain.CellPosition(3,0));')
        settle()
        for index in range(3):
            assert evaluate(HOST + 'return g.TrySwap(new BioAdaptStation.Domain.CellPosition(5,1),new BioAdaptStation.Domain.CellPosition(5,2));')
            settle()
        assert state()["failure"] == "ChildLost"
        time.sleep(.4); capture("final-child-lost-failure")
        receipt["failureArtwork"] = ["MoveLimit", "ChildLost"]
        evaluate(HOST + 'g.StartLevel(9); return true;'); time.sleep(.4); capture("final-level-9")
        print("Real level 1 budget failure and level 3 family failure passed", flush=True)

        evaluate(HOST + '''var source=(BioAdaptStation.Content.LevelCatalog)typeof(BioAdaptStation.Runtime.GameController).GetField("catalog",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(g);
var levels=source.Levels.ToArray();var last=UnityEngine.ScriptableObject.CreateInstance<BioAdaptStation.Content.LevelAsset>();last.name="October winning fixture";
last.Configure(9,"CG flow fixture","",new[]{"1111","1111","1111","1111"},new[]{"F F F S","A A A A","A A A A","A A A A"},false,1);levels[8]=last;
var catalog=UnityEngine.ScriptableObject.CreateInstance<BioAdaptStation.Content.LevelCatalog>();catalog.name="October winning fixture catalog";catalog.Configure(levels);
g.Configure(catalog,g.BoardView,g.GetComponent<BioAdaptStation.Presentation.BoardAudioFeedback>());g.StartLevel(9);g.SetSelection(new BioAdaptStation.Domain.CellPosition(0,0));return true;''')
        key("Enter"); settle(); assert state()["status"] == "Won"
        time.sleep(.4); capture("final-last-move-victory-fixture")
        click("Temporary Results/Result Card/Action Button")
        assert state()["story"] and state()["paused"]
        capture("final-ending-cg")
        click("Ending Screen/Illustration Canvas/Next Illustration")
        assert state()["home"]
        assert not evaluate(HOST + 'return g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().CanResume;')
        receipt["endingFlow"] = "Controlled winning fixture at level 9, last permitted action, real result button and CG"
        evaluate(HOST + '''g.Configure(UnityEditor.AssetDatabase.LoadAssetAtPath<BioAdaptStation.Content.LevelCatalog>("Assets/GameResources/Configurations/Levels/Level Catalog.asset"),g.BoardView,g.GetComponent<BioAdaptStation.Presentation.BoardAudioFeedback>());
foreach(var asset in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.ScriptableObject>().Where(a=>a.name.StartsWith("October winning fixture"))) UnityEngine.Object.Destroy(asset);return true;''')

        for index, (width, height) in enumerate([(1280, 720), (1440, 1080), (2560, 1080)]):
            evaluate(VIEW + f'viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture["initial"] + index}); view.Repaint(); return true;')
            time.sleep(.4)
            evaluate(HOST + 's.ShowHome(); return true;'); time.sleep(.3); capture(f"final-menu-{width}x{height}", width, height)
            evaluate(HOST + 's.StartGame(false); return true;'); time.sleep(.4); capture(f"final-board-{width}x{height}", width, height)
            dimensions = evaluate(HOST + '''var p=(UnityEngine.RectTransform)c.transform.Find("Station Scenery/Large Planet");var corners=new UnityEngine.Vector3[4];p.GetWorldCorners(corners);var edge=UnityEngine.RectTransformUtility.WorldToScreenPoint(c.worldCamera,corners[3]);
return new {width=UnityEngine.Screen.width,height=UnityEngine.Screen.height,right=edge.x,bottom=edge.y};''')
            assert (dimensions["width"], dimensions["height"]) == (width, height)
            assert abs(dimensions["right"] - width) < .5 and abs(dimensions["bottom"]) < .5
            receipt["viewports"].append(dimensions)
            evaluate(HOST + 's.OpenTutorial();return true;'); time.sleep(.4); capture(f"final-guide-{width}x{height}", width, height)
        receipt["success"] = True
        print("CG and three native Game View sizes passed", flush=True)
    finally:
        try:
            if devices:
                evaluate('foreach(var id in new[]{' + str(devices["keyboard"]) + ',' + str(devices["mouse"]) + '}) {var d=UnityEngine.InputSystem.InputSystem.GetDeviceById(id);if(d!=null) UnityEngine.InputSystem.InputSystem.RemoveDevice(d);} foreach(var id in new[]{' + ','.join(map(str,devices["ids"])) + '}) {var d=UnityEngine.InputSystem.InputSystem.GetDeviceById(id);if(d!=null) UnityEngine.InputSystem.InputSystem.EnableDevice(d);} return true;')
            evaluate(HOST + 'g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Clear();UnityEngine.Application.runInBackground=' + str(fixture["originalRunInBackground"]).lower() + ';return true;')
        finally:
            stop_editor()
            receipt["gameViewRestored"] = restore_viewports(fixture)
            receipt["captures"] = sorted(path.name for path in OUTPUT.glob("final-*.png"))
            (OUTPUT / "native-acceptance.json").write_text(json.dumps(receipt, ensure_ascii=False, indent=2), encoding="utf-8")


if __name__ == "__main__":
    main()
