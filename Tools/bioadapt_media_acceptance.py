import json
import time

import bioadapt_october_editor_acceptance as interface
from bioadapt_smoke import ROOT, call, evaluate, stop_editor, wait_for_play


OUTPUT = ROOT / "Logs/SoundTypographyAcceptance"
SLOT = "BioAdaptStation.Acceptance.Media"
HOST = interface.HOST


def observe_tutorial():
    return evaluate(HOST + '''var source=g.transform.Find("Station Audio/Tutorial Cue").GetComponent<UnityEngine.AudioSource>();
var samples=new float[2048];var spectrum=new float[2048];
UnityEditor.SessionState.SetFloat("BioAdaptStation.Media.NativeCuePeak",0);
UnityEditor.SessionState.SetBool("BioAdaptStation.Media.NativeCuePlayed",false);
UnityEditor.EditorApplication.CallbackFunction callback=()=>{
if(source==null||!UnityEditor.EditorApplication.isPlaying||!source.isPlaying)return;
if(source.isPlaying)UnityEditor.SessionState.SetBool("BioAdaptStation.Media.NativeCuePlayed",true);
source.GetOutputData(samples,0);source.GetSpectrumData(spectrum,0,UnityEngine.FFTWindow.Rectangular);
float peak=0;foreach(float sample in samples)peak=UnityEngine.Mathf.Max(peak,UnityEngine.Mathf.Abs(sample));
if(peak>UnityEditor.SessionState.GetFloat("BioAdaptStation.Media.NativeCuePeak",0))UnityEditor.SessionState.SetFloat("BioAdaptStation.Media.NativeCuePeak",peak);
};UnityEditor.EditorApplication.update+=callback;
System.AppDomain.CurrentDomain.SetData("BioAdaptStation.Media.NativeCueProbe",callback);return true;''')


def tutorial_signal():
    return evaluate('return new {played=UnityEditor.SessionState.GetBool("BioAdaptStation.Media.NativeCuePlayed",false),peak=UnityEditor.SessionState.GetFloat("BioAdaptStation.Media.NativeCuePeak",0)};')


def remove_observer():
    evaluate('''var callback=System.AppDomain.CurrentDomain.GetData("BioAdaptStation.Media.NativeCueProbe") as UnityEditor.EditorApplication.CallbackFunction;
if(callback!=null)UnityEditor.EditorApplication.update-=callback;
System.AppDomain.CurrentDomain.SetData("BioAdaptStation.Media.NativeCueProbe",null);
UnityEditor.SessionState.EraseFloat("BioAdaptStation.Media.NativeCuePeak");UnityEditor.SessionState.EraseBool("BioAdaptStation.Media.NativeCuePlayed");return true;''')


def probe():
    return evaluate(HOST + '''var music=g.GetComponentInChildren<BioAdaptStation.Presentation.StationMusicPlayer>();
var channels=g.GetComponentsInChildren<UnityEngine.AudioSource>().Select(a=>{
var samples=new float[2048];var spectrum=new float[2048];if(a.isPlaying){a.GetOutputData(samples,0);a.GetSpectrumData(spectrum,0,UnityEngine.FFTWindow.Rectangular);}
return new {a.name,clip=a.clip==null?null:a.clip.name,a.isPlaying,a.isVirtual,a.mute,a.loop,a.volume,a.timeSamples,
rms=System.Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length),peak=samples.Max(v=>System.Math.Abs(v)),spectrum=spectrum.Max()};}).ToArray();
return new {editorMuted=UnityEditor.EditorUtility.audioMasterMute,listenerVolume=UnityEngine.AudioListener.volume,listenerPaused=UnityEngine.AudioListener.pause,
context=music.GetComponent<BioAdaptStation.Presentation.StationAudioDirector>().Context.ToString(),
music=music.CurrentClip==null?null:music.CurrentClip.name,tutorial=s.IsTutorialVisible,moves=g.Snapshot.Moves,
font=c.GetComponent<BioAdaptStation.Presentation.StationTypography>().Font.name,channels};''')


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    interface.OUTPUT = OUTPUT
    if call("vm_editor_state")["isPlaying"]:
        raise RuntimeError("Run media acceptance in Edit Mode.")
    fixture = interface.create_viewports()
    muted = evaluate("return UnityEditor.EditorUtility.audioMasterMute;")
    receipt = {"success": False, "samples": {}, "originalEditorMute": muted}
    devices = None

    def record(name, expected, capture=True):
        until = time.monotonic() + 2
        while True:
            sample = probe()
            assert sample["music"] == expected, sample
            voice = [channel for channel in sample["channels"] if channel["loop"] and channel["isPlaying"] and channel["clip"] == expected]
            if len(voice) == 1 and voice[0]["rms"] > .000001 or time.monotonic() >= until:
                break
            time.sleep(.1)
        assert len(voice) == 1 and voice[0]["rms"] > 0.000001, sample
        receipt["samples"][name] = sample
        if capture:
            interface.capture("media-" + name)
        return sample

    try:
        call("clear_console")
        evaluate("UnityEditor.EditorUtility.audioMasterMute=false; return true;")
        call("editor_play"); wait_for_play(receipt)
        evaluate(HOST + 'UnityEngine.Application.runInBackground=true; g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Configure(g,"' + SLOT + '"); g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Clear(); g.GetComponentInChildren<BioAdaptStation.Presentation.StationAudioSettings>().Volume=.65f; g.GetComponent<BioAdaptStation.Presentation.StationSettings>().VolumeSlider.SetValueWithoutNotify(.65f); return true;')
        evaluate(interface.VIEW + f'viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,{fixture["initial"]}); view.Focus();view.Repaint(); return true;')
        devices = evaluate('''var original=UnityEngine.InputSystem.InputSystem.devices.Where(d=>d.enabled && (d is UnityEngine.InputSystem.Keyboard || d is UnityEngine.InputSystem.Mouse)).Select(d=>d.deviceId).ToArray();
foreach(var id in original) UnityEngine.InputSystem.InputSystem.DisableDevice(UnityEngine.InputSystem.InputSystem.GetDeviceById(id));
var k=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("MediaAcceptanceKeyboard");k.MakeCurrent();
var m=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("MediaAcceptanceMouse");m.MakeCurrent();return new {original,keyboard=k.deviceId,mouse=m.deviceId};''')
        evaluate("UnityEditor.EditorUtility.audioMasterMute=false;return true;")
        observe_tutorial()
        time.sleep(.9); record("home", "Home")
        interface.key("Space"); interface.click("Home Screen/Home Composition/Work Menu/New Work")
        time.sleep(.75); record("opening", "Story")
        until = time.monotonic() + 12
        time.sleep(6)
        while time.monotonic() < until and not probe()["tutorial"]:
            time.sleep(.12)
        sample = record("tutorial", "Levels 01-05")
        receipt["tutorialSignal"] = tutorial_signal()
        assert sample["tutorial"] and sample["moves"] == 0 and receipt["tutorialSignal"]["played"] and receipt["tutorialSignal"]["peak"] > .000001, sample
        interface.click("Tutorial Screen/Panel/Close Tutorial")
        interface.click("Toolbar/Settings"); record("settings", "Levels 01-05")
        interface.click("Settings Screen/Panel/Close Settings")
        evaluate(HOST + 'g.GetComponent<BioAdaptStation.Presentation.StationOnboarding>().AutomaticallyShow=false;g.StartLevel(6);return true;')
        time.sleep(.9); record("late-level", "Levels 06-09")
        evaluate(HOST + 'g.GetComponentsInChildren<BioAdaptStation.Presentation.StationIllustrationSequence>(true).Single(p=>p.name=="Ending Screen").Play();return true;')
        time.sleep(.9); record("ending-presenter", "Story", capture=False)
        interface.click("Ending Screen/Illustration Canvas/Next Illustration")
        time.sleep(.8); record("return-home", "Home", capture=False)
        receipt["endingScope"] = "Ending presenter activated in runtime; the complete victory/result/CG route is covered by ResultFlowTests."
        receipt["success"] = True
    finally:
        try:
            remove_observer()
            if devices:
                evaluate('foreach(var id in new[]{' + str(devices["keyboard"]) + ',' + str(devices["mouse"]) + '}) {var d=UnityEngine.InputSystem.InputSystem.GetDeviceById(id);if(d!=null) UnityEngine.InputSystem.InputSystem.RemoveDevice(d);} foreach(var id in new[]{' + ','.join(map(str, devices["original"])) + '}) {var d=UnityEngine.InputSystem.InputSystem.GetDeviceById(id);if(d!=null) UnityEngine.InputSystem.InputSystem.EnableDevice(d);} return true;')
            evaluate(HOST + 'g.GetComponent<BioAdaptStation.Runtime.CampaignProgress>().Clear(); UnityEngine.Application.runInBackground=' + str(fixture["originalRunInBackground"]).lower() + ';return true;')
        finally:
            stop_editor()
            receipt["gameViewRestored"] = interface.restore_viewports(fixture)
            evaluate("UnityEditor.EditorUtility.audioMasterMute=" + str(muted).lower() + ";return true;")
            receipt["editorAfter"] = call("vm_editor_state")
            receipt["consoleAfter"] = call("console_status")
            (OUTPUT / "native-results.json").write_text(json.dumps(receipt, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"success": receipt["success"], "samples": list(receipt["samples"]), "editorAfter": receipt["editorAfter"], "consoleAfter": receipt["consoleAfter"]}, ensure_ascii=False))


if __name__ == "__main__":
    main()
