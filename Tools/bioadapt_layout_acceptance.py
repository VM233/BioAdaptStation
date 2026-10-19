import base64
import json
import time

from bioadapt_smoke import ROOT, call, evaluate, stop_editor, wait_for_play


VIEW = '''var flags=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.FlattenHierarchy;
var assembly=typeof(UnityEditor.Editor).Assembly; var viewType=assembly.GetType("UnityEditor.GameView");
var view=UnityEditor.EditorWindow.GetWindow(viewType); var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
var sizes=sizesType.GetProperty("instance",flags).GetValue(null);
var groupType=viewType.GetProperty("currentSizeGroupType",flags).GetValue(view);
var group=sizesType.GetMethod("GetGroup",flags).Invoke(sizes,new[]{groupType}); var groupClass=group.GetType();'''


def capture_screen(path, width, height):
    capture = call("capture_game_view", source="screen", width=width, height=height)
    assert capture["source"] == "screen" and (capture["width"], capture["height"]) == (width, height)
    pixels = base64.b64decode(capture["base64"])
    assert pixels.startswith(b"\x89PNG\r\n\x1a\n")
    path.write_bytes(pixels)


def main():
    output = ROOT / "Logs/UIComposition"
    output.mkdir(parents=True, exist_ok=True)
    receipt = {"success": False, "viewports": []}
    fixture = None
    background = None
    try:
        fixture = evaluate(VIEW + '''var original=(int)viewType.GetProperty("selectedSizeIndex",flags).GetValue(view);
var initial=(int)groupClass.GetMethod("GetTotalCount",flags).Invoke(group,null);
var sizeType=assembly.GetType("UnityEditor.GameViewSize"); var fixedType=assembly.GetType("UnityEditor.GameViewSizeType");
var constructor=sizeType.GetConstructor(flags,null,new[]{fixedType,typeof(int),typeof(int),typeof(string)},null);
foreach(var dimensions in new[]{new[]{1280,720},new[]{1440,1080},new[]{2560,1080}}) {
var size=constructor.Invoke(new object[]{System.Enum.Parse(fixedType,"FixedResolution"),dimensions[0],dimensions[1],"BioAdapt Layout Acceptance"});
groupClass.GetMethod("AddCustomSize",flags).Invoke(group,new[]{size}); }
return new {original,initial};''')
        call("editor_play")
        wait_for_play(receipt)
        background = evaluate("var previous=UnityEngine.Application.runInBackground; UnityEngine.Application.runInBackground=true; return previous;")
        evaluate("UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationOnboarding>().AutomaticallyShow=false; return true;")
        for index, (width, height) in enumerate([(1280, 720), (1440, 1080), (2560, 1080)]):
            evaluate(VIEW + f'viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture["initial"] + index}); view.Repaint(); return true;')
            time.sleep(.5)
            evaluate("UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().ShowHome(); return true;")
            time.sleep(.3)
            layout = evaluate('''var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var c=g.GetComponentInChildren<UnityEngine.Canvas>();
var planet=(UnityEngine.RectTransform)c.transform.Find("Station Scenery/Large Planet"); var corners=new UnityEngine.Vector3[4]; planet.GetWorldCorners(corners);
var edge=UnityEngine.RectTransformUtility.WorldToScreenPoint(c.worldCamera,corners[3]);
var prompt=(UnityEngine.RectTransform)c.transform.Find("Station Interface/Home Screen/Start Prompt"); prompt.GetWorldCorners(corners);
var hint=UnityEngine.RectTransformUtility.WorldToScreenPoint(c.worldCamera,corners[3]);
return new {width=UnityEngine.Screen.width,height=UnityEngine.Screen.height,planetRight=edge.x,planetBottom=edge.y,promptRight=hint.x,promptBottom=hint.y,scale=c.scaleFactor};''')
            assert (layout["width"], layout["height"]) == (width, height), layout
            assert abs(layout["planetRight"] - width) < .5 and abs(layout["planetBottom"]) < .5, layout
            assert abs(layout["promptRight"] - (width - 48 * layout["scale"])) < .5, layout
            assert abs(layout["promptBottom"] - 24 * layout["scale"]) < .5, layout
            receipt["viewports"].append(layout)
            for screen in ("home", "board", "settings", "tutorial"):
                if screen == "board":
                    evaluate("UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().StartGame(); return true;")
                elif screen == "settings":
                    evaluate("UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().OpenSettings(); return true;")
                elif screen == "tutorial":
                    evaluate("UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().OpenTutorial(); return true;")
                time.sleep(.4)
                capture_screen(output / f"{screen}-{width}x{height}.png", width, height)
        receipt["success"] = True
    finally:
        try:
            if background is not None:
                evaluate("UnityEngine.Application.runInBackground=" + str(background).lower() + "; return true;")
        finally:
            stop_editor()
            if fixture is not None:
                evaluate(VIEW + f'viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture["original"]});' +
                         f'for(int i={fixture["initial"] + 2};i>={fixture["initial"]};i--) groupClass.GetMethod("RemoveCustomSize",flags).Invoke(group,new object[]{{i}}); view.Repaint(); return true;')
                receipt["gameViewRestored"] = True
            (output / "layout-results.json").write_text(json.dumps(receipt, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(receipt, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
