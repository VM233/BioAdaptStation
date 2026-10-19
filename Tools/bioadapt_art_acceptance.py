import json
from pathlib import Path
import time

from bioadapt_smoke import ROOT, call, evaluate, stop_editor, wait_for_play


def main():
    output = ROOT / "Logs/ArtIntegration/Views"
    output.mkdir(parents=True, exist_ok=True)
    evidence = {}

    def capture(name, width=1920, height=1080):
        call("screenshot", view="game", output=str(output / (name + ".png")), width=width, height=height)

    try:
        call("editor_play")
        wait_for_play(evidence)
        time.sleep(.5)
        capture("home")
        capture("home-4x3", 1440, 1080)
        evidence["home"] = evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var s=g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>(); return new { visible=s.IsHomeVisible, paused=g.IsPaused };')
        evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Configure(g,"BioAdaptStation.Acceptance.Campaign"); g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>().StartGame(false); return true;')
        evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var s=g.GetComponent<BioAdaptStation.Presentation.StationScreenFlow>(); var t=g.GetComponentInChildren<BioAdaptStation.Presentation.StationTutorial>(true); while(s.IsTutorialVisible) t.NextPage(); g.GetComponent<BioAdaptStation.Presentation.StationOnboarding>().AutomaticallyShow=false; return true;')
        for level in (1, 5, 7, 9):
            evaluate('UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>().StartLevel(' + str(level) + '); return true;')
            time.sleep(.5)
            capture("level-" + str(level))
        evidence["edge_layout"] = evaluate('var g=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Runtime.GameController>(); var mask=g.BoardView.Grid.Find("Organisms").GetComponent<UnityEngine.UI.RectMask2D>(); var a=mask.rectTransform.rect; var b=g.BoardView.Grid.rect; return new { gridWidth=b.width, maskWidth=a.width, maskHeight=a.height, padding=mask.padding.x, count=g.BoardView.VisiblePieceCount };')
        capture("level-9-4x3", 1440, 1080)
        capture("level-9-ultrawide", 2560, 1080)
        evaluate('UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().OpenSettings(); return true;')
        time.sleep(.5)
        capture("settings")
        capture("settings-4x3", 1440, 1080)
        capture("settings-ultrawide", 2560, 1080)
        evaluate('var s=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>(); s.CloseModal(); s.OpenTutorial(); return true;')
        time.sleep(.5)
        page_count = evaluate('return UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationTutorial>().PageCount;')
        for page in range(page_count):
            capture("tutorial-" + str(page + 1))
            if page < page_count - 1:
                evaluate('UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationTutorial>().NextPage(); return true;')
        capture("tutorial-final-4x3", 1440, 1080)
        capture("tutorial-final-ultrawide", 2560, 1080)
        evaluate('var s=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>(); s.CloseModal(); s.TogglePause(); return true;')
        time.sleep(.5)
        capture("pause")
        capture("pause-4x3", 1440, 1080)
        capture("pause-ultrawide", 2560, 1080)
        evidence["font"] = evaluate('var t=UnityEngine.Object.FindObjectOfType<BioAdaptStation.Presentation.StationScreenFlow>().GetComponentInChildren<UnityEngine.UI.Text>(true); return new { name=t.font.name, names=t.font.fontNames };')
        evidence["success"] = True
    finally:
        (ROOT / "Logs/ArtIntegration/visual-run.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")
        stop_editor()
    print(json.dumps(evidence, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
