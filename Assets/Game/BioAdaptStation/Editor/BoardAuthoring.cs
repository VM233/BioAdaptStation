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
        const string Root = "Assets/Game/BioAdaptStation";
        [Serializable] sealed class Source { public SourceLevel[] levels; }
        [Serializable] sealed class SourceLevel { public int number; public int size; public string title; public string intro; public bool influx; public string[] mask; public string[] board; }

        [MenuItem("Bio Adapt Station/Build Board Module")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the board in Edit Mode.");
            Directory.CreateDirectory(Root + "/Content/Levels"); Directory.CreateDirectory(Root + "/Presentation/Materials"); Directory.CreateDirectory(Root + "/Prefabs");
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(Root + "/Content/Levels.json"));
            var levels = new LevelAsset[source.levels.Length];
            for (int index = 0; index < levels.Length; index++)
            {
                var data = source.levels[index]; var level = Asset<LevelAsset>(Root + "/Content/Levels/Level" + data.number.ToString("00") + ".asset");
                level.Configure(data.number, data.title, data.intro, data.mask, data.board, data.influx); EditorUtility.SetDirty(level); levels[index] = level;
            }
            var catalog = Asset<LevelCatalog>(Root + "/Content/LevelCatalog.asset"); catalog.Configure(levels); EditorUtility.SetDirty(catalog);
            var surface = Material(Root + "/Presentation/Materials/ChalkSurface.mat", "BioAdaptStation/Chalk Surface");
            var organism = Material(Root + "/Presentation/Materials/Organism.mat", "BioAdaptStation/Chalk Organism");
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var piecePrefab = CreatePiecePrefab(organism, surface, preview);
                var module = CreateModule(catalog, surface, piecePrefab, preview);
                PrefabUtility.SaveAsPrefabAsset(module, Root + "/Prefabs/BoardModule.prefab");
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
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/BoardModule.prefab");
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
            var timer = Label("Countdown", root, new Vector2(32, 22), 13, TextAnchor.MiddleCenter, new Color(.95f, .96f, .95f));
            timer.rectTransform.anchorMin = timer.rectTransform.anchorMax = new Vector2(.79f, .22f); timer.rectTransform.anchoredPosition = Vector2.zero;
            var family = Label("Family", root, new Vector2(22, 18), 11, TextAnchor.MiddleCenter, new Color(.83f, .85f, .83f));
            family.rectTransform.anchorMin = family.rectTransform.anchorMax = new Vector2(.21f, .25f); family.rectTransform.anchoredPosition = Vector2.zero;
            var horizontal = Graphic("Horizontal Adaptation", root, new Vector2(12, 3), plate); horizontal.SetData(new Vector4(5, 1, 4, 0), Vector4.zero);
            ((RectTransform)horizontal.transform).anchorMin = ((RectTransform)horizontal.transform).anchorMax = new Vector2(.39f, .2f);
            var vertical = Graphic("Vertical Adaptation", root, new Vector2(3, 12), plate); vertical.SetData(new Vector4(5, 1, .25f, 0), Vector4.zero);
            ((RectTransform)vertical.transform).anchorMin = ((RectTransform)vertical.transform).anchorMax = new Vector2(.56f, .2f);
            view.Configure(body, timer, family, horizontal, vertical);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Root + "/Prefabs/Organism.prefab"); UnityEngine.Object.DestroyImmediate(root.gameObject); return prefab.GetComponent<PieceView>();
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
            var input = panel.gameObject.AddComponent<BoardInput>(); input.Configure(controller);
            var view = panel.gameObject.AddComponent<BoardView>();
            var serial = Label("Board Serial", panel, new Vector2(500, 26), 13, TextAnchor.MiddleCenter, new Color(.58f, .6f, .57f)); serial.rectTransform.anchoredPosition = new Vector2(0, 372);
            var grid = Rect("Grid", panel, Vector2.one * 684); grid.anchoredPosition = new Vector2(0, 10);
            var cells = Rect("Cell Plates", grid, grid.sizeDelta);
            var cursor = Graphic("Exchange Frame", grid, new Vector2(200, 100), surface); cursor.SetData(new Vector4(2, 1, 2, 0), new Vector4(.8f, 0, 0, 0));
            var organisms = Rect("Organisms", grid, grid.sizeDelta); organisms.gameObject.AddComponent<RectMask2D>();
            var fxRect = Rect("Reactions", grid, grid.sizeDelta); var fx = fxRect.gameObject.AddComponent<BoardEffects>(); fx.Configure(surface);
            var hint = Label("Board Controls", panel, new Vector2(600, 32), 12, TextAnchor.MiddleCenter, new Color(.57f, .59f, .56f)); hint.rectTransform.anchoredPosition = new Vector2(0, -370);
            var corner = Label("Origin", panel, new Vector2(25, 20), 11, TextAnchor.MiddleCenter, new Color(.45f, .47f, .44f)); corner.text = "+"; corner.rectTransform.anchoredPosition = new Vector2(-358, 347);
            view.Configure(grid, cells, organisms, piece, cursor, fx, surface, serial, hint); controller.Configure(catalog, view, audio);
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
        static Text Label(string name, Transform parent, Vector2 size, int fontSize, TextAnchor alignment, Color color)
        {
            var rect = Rect(name, parent, size); rect.gameObject.AddComponent<CanvasRenderer>(); var text = rect.gameObject.AddComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize; text.alignment = alignment; text.color = color; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow; return text;
        }
        static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
