using System;
using System.IO;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

namespace BioAdaptStation.Editor
{
    public static class BoardAuthoring
    {
        const string LevelsRoot = "Assets/GameResources/Configurations/Levels";

        const string MaterialsRoot = "Assets/GameResources/Materials/Board";

        const string PrefabsRoot = "Assets/GameResources/Prefabs/UI/Board";
        [Serializable] sealed class Source { public SourceLevel[] levels; }
        [Serializable] sealed class SourceLevel { public int number; public int size; public string title; public string intro; public bool influx; public string[] mask; public string[] board; }

        [MenuItem("Bio Adapt Station/Build Board Module")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the board in Edit Mode.");
            Directory.CreateDirectory(LevelsRoot); Directory.CreateDirectory(MaterialsRoot); Directory.CreateDirectory(PrefabsRoot);
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(LevelsRoot + "/Levels.json"));
            var levels = new LevelAsset[source.levels.Length];
            for (int index = 0; index < levels.Length; index++)
            {
                var data = source.levels[index]; var level = Asset<LevelAsset>(LevelsRoot + "/Level " + data.number.ToString("00") + ".asset");
                level.Configure(data.number, data.title, data.intro, data.mask, data.board, data.influx); EditorUtility.SetDirty(level); levels[index] = level;
            }
            var catalog = Asset<LevelCatalog>(LevelsRoot + "/Level Catalog.asset"); catalog.Configure(levels); EditorUtility.SetDirty(catalog);
            var surface = Material(MaterialsRoot + "/Chalk Surface.mat", "BioAdaptStation/Chalk Surface");
            var organism = Material(MaterialsRoot + "/Organism.mat", "BioAdaptStation/Chalk Organism");
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var piecePrefab = CreatePiecePrefab(organism, surface, preview);
                var module = CreateModule(catalog, surface, piecePrefab, preview);
                PrefabUtility.SaveAsPrefabAsset(module, PrefabsRoot + "/Board Module.prefab");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("BIOADAPT_BOARD_MODULE_CREATED");
        }
        [MenuItem("Bio Adapt Station/Install Module In Main Scene")]
        public static void InstallInMainScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install the board in Edit Mode.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Main.unity" || scene.isDirty) throw new InvalidOperationException("Open the saved Main scene before installation.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsRoot + "/Board Module.prefab");
            if (prefab == null) throw new InvalidOperationException("Build the module first.");
            GameObject module = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.GetComponent<GameController>() != null) module = root;
            if (module == null) module = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camera = go.GetComponent<Camera>(); go.tag = "MainCamera"; go.transform.position = new Vector3(0, 0, -10);
            }
            camera.orthographic = true; camera.orthographicSize = 5; camera.backgroundColor = new Color(.027f, .031f, .029f); camera.clearFlags = CameraClearFlags.SolidColor;
            module.GetComponentInChildren<Canvas>().worldCamera = camera;
            var eventSystem = UnityEngine.Object.FindObjectOfType<EventSystem>();
            if (eventSystem == null) eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            var legacyInput = eventSystem.GetComponent<StandaloneInputModule>(); if (legacyInput != null) UnityEngine.Object.DestroyImmediate(legacyInput);
            var input = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (input == null) { input = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>(); input.AssignDefaultActions(); }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Debug.Log("BIOADAPT_MAIN_SCENE_READY");
        }
        [MenuItem("Bio Adapt Station/Update Board Presentation")]
        public static void UpdatePresentation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Update the board in Edit Mode.");
            var surface = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Chalk Surface.mat");
            var piecePath = PrefabsRoot + "/Organism.prefab";
            var piece = PrefabUtility.LoadPrefabContents(piecePath);
            try
            {
                RemoveLabels(piece); ConfigureIndicators(piece.GetComponent<PieceView>(), surface);
                PrefabUtility.SaveAsPrefabAsset(piece, piecePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(piece); }
            var modulePath = PrefabsRoot + "/Board Module.prefab";
            var module = PrefabUtility.LoadPrefabContents(modulePath);
            try
            {
                RemoveLabels(module);
                var controller = module.GetComponent<GameController>();
                var panel = module.GetComponentInChildren<BoardView>().transform;
                var motion = panel.GetComponent<BoardAmbientMotion>();
                if (motion == null) motion = panel.gameObject.AddComponent<BoardAmbientMotion>();
                motion.Configure(controller); ConfigureFrameMotion(module); ConfigureResultPanel(module, surface);
                PrefabUtility.SaveAsPrefabAsset(module, modulePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(module); }
            AssetDatabase.SaveAssets(); Debug.Log("BIOADAPT_PRESENTATION_UPDATED");
        }
        [MenuItem("Bio Adapt Station/Update Board Frame Motion")]
        public static void UpdateFrameMotion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Update the frame in Edit Mode.");
            var path = PrefabsRoot + "/Board Module.prefab"; var module = PrefabUtility.LoadPrefabContents(path);
            try { ConfigureFrameMotion(module); PrefabUtility.SaveAsPrefabAsset(module, path); }
            finally { PrefabUtility.UnloadPrefabContents(module); }
            AssetDatabase.SaveAssets(); Debug.Log("BIOADAPT_FRAME_MOTION_UPDATED");
        }
        static void ConfigureFrameMotion(GameObject module)
        {
            var frame = module.GetComponentInChildren<BoardView>().transform.Find("Hand Drawn Frame").GetComponent<OrganicGraphic>();
            var motion = frame.GetComponent<BoardFrameMotion>();
            if (motion == null) motion = frame.gameObject.AddComponent<BoardFrameMotion>();
            motion.Configure(module.GetComponent<GameController>(), frame);
        }
        static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        static Material Material(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName); if (shader == null) throw new InvalidOperationException("Missing shader " + shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            else material.shader = shader;
            EditorUtility.SetDirty(material); return material;
        }
        static PieceView CreatePiecePrefab(Material organism, Material plate, UnityEngine.SceneManagement.Scene preview)
        {
            var root = Rect("Organism", null, Vector2.one * 100); var view = root.gameObject.AddComponent<PieceView>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, preview);
            var body = Graphic("Body", root, Vector2.one * 100, organism); Stretch((RectTransform)body.transform);
            var horizontal = Graphic("Horizontal Adaptation", root, new Vector2(12, 3), plate); horizontal.SetData(new Vector4(5, 1, 4, 0), Vector4.zero);
            ((RectTransform)horizontal.transform).anchorMin = ((RectTransform)horizontal.transform).anchorMax = new Vector2(.39f, .2f);
            var vertical = Graphic("Vertical Adaptation", root, new Vector2(3, 12), plate); vertical.SetData(new Vector4(5, 1, .25f, 0), Vector4.zero);
            ((RectTransform)vertical.transform).anchorMin = ((RectTransform)vertical.transform).anchorMax = new Vector2(.56f, .2f);
            ConfigureIndicators(view, plate);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabsRoot + "/Organism.prefab"); UnityEngine.Object.DestroyImmediate(root.gameObject); return prefab.GetComponent<PieceView>();
        }
        static GameObject CreateModule(LevelCatalog catalog, Material surface, PieceView piece, UnityEngine.SceneManagement.Scene preview)
        {
            var root = new GameObject("Bio Adapt Station Board"); root.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            var controller = root.AddComponent<GameController>(); var audio = root.AddComponent<BoardAudioFeedback>();
            var canvasRect = Rect("Board Canvas", root.transform, Vector2.zero);
            var canvas = canvasRect.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.planeDistance = 1;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            var scaler = canvasRect.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();
            var panel = Rect("Board Panel", canvasRect, new Vector2(804, 842));
            var frame = Graphic("Hand Drawn Frame", panel, panel.sizeDelta, surface); frame.raycastTarget = true; frame.SetData(new Vector4(0, 13, 804f / 842, 0), Vector4.zero);
            frame.gameObject.AddComponent<BoardFrameMotion>().Configure(controller, frame);
            var input = panel.gameObject.AddComponent<BoardInput>(); input.Configure(controller);
            var view = panel.gameObject.AddComponent<BoardView>();
            panel.gameObject.AddComponent<BoardAmbientMotion>().Configure(controller);
            var grid = Rect("Grid", panel, Vector2.one * 684); grid.anchoredPosition = new Vector2(0, 10);
            var cells = Rect("Cell Plates", grid, grid.sizeDelta);
            var cursor = Graphic("Exchange Frame", grid, new Vector2(200, 100), surface); cursor.SetData(new Vector4(2, 1, 2, 0), new Vector4(.8f, 0, 0, 0));
            var organisms = Rect("Organisms", grid, grid.sizeDelta); organisms.gameObject.AddComponent<RectMask2D>();
            var fxRect = Rect("Reactions", grid, grid.sizeDelta); var fx = fxRect.gameObject.AddComponent<BoardEffects>(); fx.Configure(surface);
            view.Configure(grid, cells, organisms, piece, cursor, fx, surface); controller.Configure(catalog, view, audio);
            ConfigureResultPanel(root, surface);
            root.SetActive(true); return root;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform; if (parent != null) rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.sizeDelta = size; return rect;
        }
        static OrganicGraphic Graphic(string name, Transform parent, Vector2 size, Material material)
        {
            var rect = Rect(name, parent, size); var graphic = rect.gameObject.AddComponent<OrganicGraphic>(); graphic.material = material; graphic.raycastTarget = false; return graphic;
        }
        static void ConfigureIndicators(PieceView view, Material surface)
        {
            var root = view.transform;
            var pips = Indicator("Action Pips", root, new Vector2(36, 12), new Vector2(.78f, .18f), surface);
            pips.SetData(new Vector4(8, 3, 3, 0), new Vector4(3, 0, 0, 0));
            var family = Indicator("Family Mark", root, new Vector2(22, 18), new Vector2(.22f, .2f), surface);
            family.SetData(new Vector4(9, 1, 22f / 18, 0), Vector4.zero);
            view.Configure(root.Find("Body").GetComponent<OrganicGraphic>(), pips, family, root.Find("Horizontal Adaptation").GetComponent<OrganicGraphic>(), root.Find("Vertical Adaptation").GetComponent<OrganicGraphic>());
        }
        static OrganicGraphic Indicator(string name, Transform root, Vector2 size, Vector2 anchor, Material surface)
        {
            var existing = root.Find(name);
            var graphic = existing == null ? Graphic(name, root, size, surface) : existing.GetComponent<OrganicGraphic>();
            var rect = (RectTransform)graphic.transform;
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
            graphic.material = surface; graphic.raycastTarget = false; graphic.gameObject.SetActive(false); return graphic;
        }
        static void RemoveLabels(GameObject root)
        {
            foreach (var label in root.GetComponentsInChildren<Text>(true)) UnityEngine.Object.DestroyImmediate(label.gameObject);
        }
        static void ConfigureResultPanel(GameObject module, Material material)
        {
            var canvas = module.GetComponentInChildren<Canvas>().transform;
            var previous = canvas.Find("Temporary Results");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var surface = Rect("Temporary Results", canvas, Vector2.zero); Stretch(surface);
            var fade = surface.gameObject.AddComponent<CanvasGroup>();
            var shade = Rect("Board Dimmer", surface, new Vector2(820, 850));
            var dimmer = shade.gameObject.AddComponent<Image>(); dimmer.color = new Color(0, 0, 0, .62f);
            var card = Rect("Result Card", surface, new Vector2(236, 222));
            var plate = Graphic("Result Frame", card, card.sizeDelta, material); plate.SetData(new Vector4(0, 7, 236f / 222, 0), Vector4.zero);
            var badge = Graphic("Result Mark", card, Vector2.one * 100, material); ((RectTransform)badge.transform).anchoredPosition = new Vector2(0, 28);
            var action = Graphic("Result Action", card, new Vector2(86, 50), material); ((RectTransform)action.transform).anchoredPosition = new Vector2(0, -61); action.raycastTarget = true;
            var button = action.gameObject.AddComponent<Button>(); button.targetGraphic = action;
            var colors = button.colors; colors.normalColor = new Color(.82f, .82f, .82f); colors.highlightedColor = Color.white; colors.pressedColor = new Color(.58f, .58f, .58f); button.colors = colors;
            var result = module.GetComponent<TemporaryResultPanel>();
            if (result == null) result = module.AddComponent<TemporaryResultPanel>();
            result.Configure(module.GetComponent<GameController>(), surface.gameObject, card, fade, badge, action, button);
        }
        static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
