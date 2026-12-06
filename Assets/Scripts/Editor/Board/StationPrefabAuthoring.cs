using System.Linq;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using UnityEditor;
using UnityEngine;

namespace BioAdaptStation.Editor
{
    public static class StationPrefabAuthoring
    {
        const string Root = "Assets/GameResources/Prefabs";

        [MenuItem("Bio Adapt Station/Update UI Composition")]
        public static void UpdateComposition()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Update UI composition in Edit Mode.");
            const string path = Root + "/UI/Board/Board Module.prefab";
            var module = PrefabUtility.LoadPrefabContents(path);
            try
            {
                FigmaArtAuthoring.ConfigureModule(module);
                PrefabUtility.SaveAsPrefabAsset(module, path); AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(module); }
        }

        public static void Relocate(Transform source, string name, Transform destination)
        {
            var previous = source.Find(name);
            if (previous != null && destination.Find(name) == null) previous.SetParent(destination, false);
        }

        public static void Prepare(GameObject module)
        {
            var instances = module.GetComponentsInChildren<Transform>(true)
                .Where(t => t != module.transform && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)).ToArray();
            foreach (var instance in instances)
                PrefabUtility.UnpackPrefabInstance(instance.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        public static void Compose(GameObject module)
        {
            var game = module.GetComponent<GameController>();
            var broadcasts = module.GetComponentsInChildren<SpriteSequencePlayer>(true);
            var input = module.GetComponentInChildren<BoardInput>(true);
            var ambient = module.GetComponentInChildren<BoardAmbientMotion>(true);
            var frame = module.GetComponentInChildren<BoardFrameMotion>(true);
            var audio = module.GetComponentInChildren<StationAudioDirector>(true);
            foreach (var broadcast in broadcasts) broadcast.Bind(null);
            input.Configure(null); ambient.Configure(null); frame.Configure(null, frame.GetComponent<OrganicGraphic>());
            var binding = module.GetComponent<StationPresentationBinding>();
            if (binding == null) binding = module.AddComponent<StationPresentationBinding>();
            binding.Configure(game, broadcasts, input, ambient, frame, audio);

            if (audio != null) Save(audio.transform, "Audio/Station Audio");

            var canvas = module.GetComponentInChildren<Canvas>(true).transform;
            Save(canvas.Find("Station Backdrop"), "Environment/Station Backdrop");
            Save(canvas.Find("Station Scenery"), "Environment/Station Scenery");
            Save(canvas.Find("Board Panel"), "UI/Board/Board Surface");
            var ui = canvas.Find("Station Interface");
            Save(ui.Find("Status HUD"), "UI/HUD/Station HUD");
            Save(ui.Find("Toolbar/Influx Preview"), "UI/HUD/Influx Preview");
            Save(ui.Find("Toolbar"), "UI/HUD/Station Toolbar");
            Save(ui.Find("Home Screen"), "UI/Home/Home Screen");
            Save(ui.Find("Settings Screen"), "UI/Settings/Settings Screen");
            Save(ui.Find("Pause Screen"), "UI/Pause/Pause Screen");
            Save(ui.Find("Tutorial Screen"), "UI/Tutorial/Tutorial Screen");
            Save(ui.Find("Opening Story"), "UI/Story/Opening Story");
            Save(ui.Find("Ending Screen"), "UI/Story/Ending Screen");
            Save(ui.Find("Temporary Results"), "UI/Results/Result Screen");
        }

        static void Save(Transform target, string relativePath)
        {
            string path = Root + "/" + relativePath + ".prefab";
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            PrefabUtility.SaveAsPrefabAssetAndConnect(target.gameObject, path, InteractionMode.AutomatedAction);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); string parent = path.Substring(0, slash);
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
