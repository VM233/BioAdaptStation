using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Editor
{
    public static class StationInterfaceAuthoring
    {
        internal static readonly Color Ink = new Color(.04f, .07f, .09f);
        internal static readonly Color Lime = new Color(.72f, 1, .3f);
        const string Images = "Assets/GameResources/Images/";

        public static void Configure(GameObject module)
        {
            var game = module.GetComponent<GameController>();
            var canvas = module.GetComponentInChildren<Canvas>(true).transform;
            var root = Rect("Station Interface", canvas, Vector2.zero); Stretch(root); root.SetAsLastSibling();
            var layout = Rect("Toolbar", root, new Vector2(620, 140));
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(0, 1); layout.anchoredPosition = Vector2.zero;
            var options = Icon("Settings", layout, "UI/Icons/Settings", new Vector2(88, 66));
            var pauseRect = Rect("Pause", layout, new Vector2(102, 102)); Position(pauseRect, new Vector2(198, 66));
            var oldPauseGraphic = pauseRect.GetComponent<StationPauseGraphic>(); if (oldPauseGraphic != null) Object.DestroyImmediate(oldPauseGraphic);
            var pauseHit = pauseRect.GetComponent<Image>(); if (pauseHit == null) pauseHit = pauseRect.gameObject.AddComponent<Image>();
            pauseHit.sprite = null; pauseHit.color = Color.clear; pauseHit.raycastTarget = true;
            var pauseVisual = Rect("Press Visual", pauseRect, Vector2.zero); Stretch(pauseVisual);
            if (pauseVisual.GetComponent<CanvasRenderer>() == null) pauseVisual.gameObject.AddComponent<CanvasRenderer>();
            var pauseGraphic = pauseVisual.GetComponent<StationPauseGraphic>();
            if (pauseGraphic == null) pauseGraphic = pauseVisual.gameObject.AddComponent<StationPauseGraphic>();
            pauseGraphic.raycastTarget = false;
            var pause = pauseRect.GetComponent<Button>(); if (pause == null) pause = pauseRect.gameObject.AddComponent<Button>();
            pause.targetGraphic = pauseGraphic; pause.navigation = new Navigation { mode = Navigation.Mode.None };
            if (pauseRect.GetComponent<ElasticButtonFeedback>() == null) pauseRect.gameObject.AddComponent<ElasticButtonFeedback>();
            var help = Icon("Tutorial", layout, "UI/Icons/Tutorial", new Vector2(306, 66));
            var restart = Icon("Restart", layout, "UI/Icons/Restart", new Vector2(400, 66));

            var hud = module.GetComponent<StationHud>(); if (hud == null) hud = module.AddComponent<StationHud>();
            var hudRoot = root.Find("Status HUD");
            hudRoot.SetAsFirstSibling(); layout.SetSiblingIndex(1);
            StationPrefabAuthoring.Relocate(layout, "Move Counter", hudRoot);
            StationPrefabAuthoring.Relocate(layout, "Remaining Percentage", hudRoot);
            var battery = hudRoot.Find("Battery Artwork").GetComponent<Image>();
            battery.type = Image.Type.Filled; battery.fillMethod = Image.FillMethod.Horizontal; battery.fillOrigin = 0; battery.fillAmount = 1;
            var counter = Label("Move Counter", hudRoot, "行动步数：0/8", 35, Lime, new Vector2(340, 80)); Position(counter.transform, new Vector2(370, 470));
            counter.resizeTextForBestFit = true; counter.resizeTextMinSize = 24; counter.resizeTextMaxSize = 35;
            var percentage = Label("Remaining Percentage", hudRoot, "100%", 30, Lime, new Vector2(104, 64));
            Position(percentage.transform, new Vector2(493, 251)); percentage.horizontalOverflow = HorizontalWrapMode.Overflow;
            hud.Configure(game, battery, counter, percentage);

            var flow = module.GetComponent<StationScreenFlow>(); if (flow == null) flow = module.AddComponent<StationScreenFlow>();
            var home = StationArtworkScreensAuthoring.Home(root, out var start, out var prompt, out var homeView, out var homeActions);
            var progress = module.GetComponent<CampaignProgress>(); if (progress == null) progress = module.AddComponent<CampaignProgress>();
            progress.Configure(game);

            var settings = Modal("Settings Screen", root, out var settingsPanel, new Vector2(920, 540));
            Paper(settingsPanel); LabelAt("Title", settingsPanel, "设置", 48, Ink, new Vector2(0, 185), new Vector2(600, 75));
            LabelAt("Volume Label", settingsPanel, "总音量", 29, Ink, new Vector2(-240, 75), new Vector2(220, 60));
            var volume = VolumeSlider(settingsPanel);
            var fullscreen = Fullscreen(settingsPanel);
            var closeSettings = TextButton("Close Settings", settingsPanel, "返回", new Vector2(0, -170), new Vector2(280, 70));
            var settingsActions = Actions(settings, new[] { closeSettings }, new[] { StationWindowCommand.Close });
            var preferences = module.GetComponent<StationSettings>(); if (preferences == null) preferences = module.AddComponent<StationSettings>();
            preferences.Configure(module.GetComponentInChildren<StationAudioSettings>(true), volume, fullscreen);

            var paused = Modal("Pause Screen", root, out var pausePanel, new Vector2(920, 540));
            Paper(pausePanel); LabelAt("Title", pausePanel, "已暂停", 48, Ink, new Vector2(0, 185), new Vector2(600, 75));
            var pauseActions = Actions(paused, new[] {
                TextButton("Continue", pausePanel, "继续", new Vector2(0, 65), new Vector2(360, 68)),
                TextButton("Restart Level", pausePanel, "重新开始", new Vector2(0, -25), new Vector2(360, 68)),
                TextButton("Return Home", pausePanel, "返回首页", new Vector2(0, -115), new Vector2(360, 68)) },
                new[] { StationWindowCommand.Continue, StationWindowCommand.Restart, StationWindowCommand.Home });

            var tutorial = StationArtworkScreensAuthoring.Tutorial(root, out var guide, out var tutorialNext, out var tutorialPicture, out var tutorialActions);
            var opening = StationArtworkScreensAuthoring.Sequence("Opening Story", root, new[] { "Arrival", "Factor", "Operators" }, timed: true);
            var ending = StationArtworkScreensAuthoring.Sequence("Ending Screen", root, new[] { "Ending" });
            ConfigurePreview(module, layout);
            flow.Configure(game, home.gameObject, settings.gameObject, tutorial.gameObject, paused.gameObject, guide, pauseGraphic, start, options, help, pause, restart,
                new[] { homeActions, settingsActions, pauseActions, tutorialActions }, homeView, opening, ending, progress);
            module.GetComponent<TemporaryResultPanel>().BindFlow(flow);
            var onboarding = module.GetComponent<StationOnboarding>(); if (onboarding == null) onboarding = module.AddComponent<StationOnboarding>();
            onboarding.Configure(game, flow, CreateGuides((LevelCatalog)new SerializedObject(game).FindProperty("catalog").objectReferenceValue));
            foreach (var button in module.GetComponentsInChildren<Button>(true))
            {
                var feedback = button.GetComponent<ElasticButtonFeedback>();
                if (feedback == null) feedback = button.gameObject.AddComponent<ElasticButtonFeedback>();
                feedback.Configure(button == start ? prompt.rectTransform : button == tutorialNext ? tutorialPicture.rectTransform : ButtonVisual(button));
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            var typography = canvas.GetComponent<StationTypography>(); if (typography == null) typography = canvas.gameObject.AddComponent<StationTypography>();
            typography.Configure(InterfaceFont());
            var results = root.Find("Temporary Results"); if (results != null) results.SetSiblingIndex(2);
            home.gameObject.SetActive(true); settings.gameObject.SetActive(false); tutorial.gameObject.SetActive(false); paused.gameObject.SetActive(false);
            opening.gameObject.SetActive(false); ending.gameObject.SetActive(false);
        }

        static Slider VolumeSlider(Transform parent)
        {
            var track = Picture("Volume", parent, null); track.color = new Color(.1f, .15f, .17f, .3f);
            track.rectTransform.sizeDelta = new Vector2(410, 16); track.rectTransform.anchoredPosition = new Vector2(130, 75); track.raycastTarget = true;
            var slider = track.GetComponent<Slider>(); if (slider == null) slider = track.gameObject.AddComponent<Slider>();
            var fill = Picture("Fill", track.transform, null); fill.color = Lime; Stretch(fill.rectTransform);
            var handle = Picture("Handle", track.transform, null); handle.color = Ink; handle.rectTransform.sizeDelta = new Vector2(24, 42);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1; slider.direction = Slider.Direction.LeftToRight;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        static Toggle Fullscreen(Transform parent)
        {
            var area = Picture("Fullscreen", parent, null); area.color = Color.clear; area.raycastTarget = true;
            area.rectTransform.sizeDelta = new Vector2(660, 65); area.rectTransform.anchoredPosition = new Vector2(0, -35);
            var toggle = area.GetComponent<Toggle>(); if (toggle == null) toggle = area.gameObject.AddComponent<Toggle>();
            var box = Picture("Box", area.transform, null); box.color = Ink; box.rectTransform.sizeDelta = new Vector2(40, 40); box.rectTransform.anchoredPosition = new Vector2(270, 0);
            var mark = Picture("Check", box.transform, null); mark.color = Lime; mark.rectTransform.sizeDelta = new Vector2(24, 24);
            toggle.targetGraphic = box; toggle.graphic = mark; toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            LabelAt("Label", area.transform, "全屏显示", 29, Ink, new Vector2(-240, 0), new Vector2(220, 60));
            return toggle;
        }

        static void Paper(Transform parent)
        {
            var paper = Picture("Paper", parent, "UI/Results/Victory Paper"); Stretch(paper.rectTransform); paper.transform.SetAsFirstSibling();
            var border = Picture("Paper Border", parent, "UI/Results/Result Border"); Stretch(border.rectTransform); border.transform.SetSiblingIndex(1);
        }

        internal static RectTransform Modal(string name, Transform parent, out RectTransform panel, Vector2 size)
        {
            var root = Rect(name, parent, Vector2.zero); Stretch(root);
            var dimmer = Picture("Dimmer", root, null); Stretch(dimmer.rectTransform); dimmer.color = new Color(.005f, .012f, .025f, .82f); dimmer.raycastTarget = true;
            panel = Rect("Panel", root, size);
            var group = root.GetComponent<CanvasGroup>(); if (group == null) group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 1;
            var entrance = root.GetComponent<ModalEntrance>(); if (entrance == null) entrance = root.gameObject.AddComponent<ModalEntrance>(); entrance.Configure(panel, group);
            return root;
        }

        internal static Button Icon(string name, Transform parent, string path, Vector2 position)
        {
            var button = Button(name, parent, new Vector2(96, 100)); Position(button.transform, position); button.GetComponent<Image>().color = Color.clear;
            var icon = Picture("Icon", button.transform, path); icon.preserveAspect = true; icon.rectTransform.sizeDelta = new Vector2(76, 82);
            button.targetGraphic = icon;
            return button;
        }

        internal static Button TextButton(string name, Transform parent, string title, Vector2 position, Vector2 size)
        {
            var button = Button(name, parent, size); ((RectTransform)button.transform).anchoredPosition = position; button.GetComponent<Image>().color = Ink;
            var label = Label("Label", button.transform, title, 29, Lime, size - new Vector2(12, 6)); label.raycastTarget = false;
            return button;
        }

        internal static Button Button(string name, Transform parent, Vector2 size)
        {
            var rect = Rect(name, parent, size); var background = rect.GetComponent<Image>(); if (background == null) background = rect.gameObject.AddComponent<Image>();
            background.raycastTarget = true;
            var button = rect.GetComponent<Button>(); if (button == null) button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background; button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors; colors.highlightedColor = new Color(.76f, 1, .5f); colors.pressedColor = new Color(.58f, .75f, .38f); button.colors = colors;
            if (rect.GetComponent<ElasticButtonFeedback>() == null) rect.gameObject.AddComponent<ElasticButtonFeedback>();
            return button;
        }

        internal static StationWindowActions Actions(Transform root, Button[] buttons, StationWindowCommand[] commands)
        {
            foreach (var button in buttons)
                for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(button.onClick, i);
            var actions = root.GetComponent<StationWindowActions>();
            if (actions == null) actions = root.gameObject.AddComponent<StationWindowActions>();
            actions.Configure(buttons, commands); return actions;
        }

        internal static Text LabelAt(string name, Transform parent, string value, int size, Color color, Vector2 position, Vector2 dimensions)
        {
            var label = Label(name, parent, value, size, color, dimensions); label.rectTransform.anchoredPosition = position; return label;
        }

        internal static Text Label(string name, Transform parent, string value, int size, Color color, Vector2 dimensions)
        {
            var rect = Rect(name, parent, dimensions); var text = rect.GetComponent<Text>(); if (text == null) text = rect.gameObject.AddComponent<Text>();
            text.text = value; text.font = InterfaceFont(); text.fontSize = size; text.fontStyle = FontStyle.Normal; text.color = color;
            text.alignment = TextAnchor.MiddleCenter; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false; text.supportRichText = false; return text;
        }

        internal static Image Picture(string name, Transform parent, string path)
        {
            var rect = Rect(name, parent, Vector2.zero); var image = rect.GetComponent<Image>(); if (image == null) image = rect.gameObject.AddComponent<Image>();
            image.sprite = path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(Images + path + ".png"); image.color = Color.white; image.raycastTarget = false; return image;
        }

        static Font InterfaceFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(StationAudioAuthoring.FontPath);
            if (font == null) throw new System.InvalidOperationException("Missing station typeface.");
            return font;
        }

        internal static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            if (name != "Press Visual" && parent.GetComponent<Button>() != null && parent.Find("Press Visual") != null) parent = parent.Find("Press Visual");
            var child = parent.Find(name); var rect = child == null ? (RectTransform)new GameObject(name, typeof(RectTransform)).transform : (RectTransform)child;
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size; rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity; return rect;
        }

        internal static void Position(Transform transform, Vector2 pixels)
        {
            var rect = (RectTransform)transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.anchoredPosition = new Vector2(pixels.x, -pixels.y);
        }

        internal static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

        static RectTransform ButtonVisual(Button button)
        {
            var visual = Rect("Press Visual", button.transform, Vector2.zero); Stretch(visual);
            var children = new List<Transform>();
            foreach (Transform child in button.transform) if (child != visual) children.Add(child);
            foreach (var child in children) child.SetParent(visual, false);
            var hit = button.GetComponent<Image>();
            if (hit != null && (hit.sprite != null || hit.color.a > 0))
            {
                var image = visual.GetComponent<Image>(); if (image == null) image = visual.gameObject.AddComponent<Image>();
                image.sprite = hit.sprite; image.color = hit.color; image.material = hit.material; image.type = hit.type;
                image.preserveAspect = hit.preserveAspect; image.maskable = hit.maskable; image.raycastTarget = false;
                if (button.targetGraphic == hit) button.targetGraphic = image;
                hit.sprite = null; hit.color = Color.clear; hit.material = null; hit.type = Image.Type.Simple;
            }
            if (hit != null) hit.raycastTarget = true;
            return visual;
        }

        static void ConfigurePreview(GameObject module, Transform parent)
        {
            var root = Rect("Influx Preview", parent, new Vector2(235, 250)); Position(root, new Vector2(760, 238));
            var title = LabelAt("Countdown", root, "", 25, Lime, new Vector2(0, 105), new Vector2(235, 45));
            var background = Picture("Preview Backdrop", root, null); background.color = new Color(.015f, .04f, .07f, .8f);
            background.rectTransform.sizeDelta = new Vector2(235, 191); background.rectTransform.anchoredPosition = new Vector2(0, -10); background.transform.SetAsFirstSibling();
            var body = new Image[40]; var head = new Image[40];
            for (int row = 0; row < 5; row++) for (int col = 0; col < 8; col++)
            {
                int index = row * 8 + col;
                var pawn = Rect("Waiting " + row + " " + col, root, new Vector2(56, 56));
                pawn.anchoredPosition = new Vector2((col - 3.5f) * 27, 62 - row * 36);
                body[index] = Picture("Body", pawn, null); Stretch(body[index].rectTransform);
                head[index] = Picture("Head", pawn, null); Stretch(head[index].rectTransform);
            }
            var preview = module.GetComponent<StationInfluxPreview>(); if (preview == null) preview = module.AddComponent<StationInfluxPreview>();
            preview.Configure(module.GetComponent<GameController>(), AssetDatabase.LoadAssetAtPath<PassengerArtCatalog>(FigmaArtAuthoring.CatalogPath), root.gameObject, title, body, head);
        }

        static TutorialGuideCatalog CreateGuides(LevelCatalog levels)
        {
            const string directory = "Assets/GameResources/Configurations/UI";
            const string path = directory + "/Tutorial Guides.asset";
            if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets/GameResources/Configurations", "UI");
            var catalog = AssetDatabase.LoadAssetAtPath<TutorialGuideCatalog>(path);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<TutorialGuideCatalog>(); AssetDatabase.CreateAsset(catalog, path); }
            var entries = new List<LevelTutorialGuide>(); var introduced = new HashSet<TutorialTopic>();
            for (int index = 0; index < levels.Count; index++)
            {
                var definition = levels.Levels[index].CreateDefinition(); var topics = new List<TutorialTopic>();
                if (index == 0) { topics.Add(TutorialTopic.Movement); topics.Add(TutorialTopic.Exchange); topics.Add(TutorialTopic.Adaptation); topics.Add(TutorialTopic.Mission); }
                bool squid = false, family = false, spore = false;
                for (int row = 0; row < definition.Size; row++) for (int col = 0; col < definition.Size; col++)
                {
                    var kind = definition.GetInitialKind(new CellPosition(row, col));
                    squid |= kind == PieceKind.Squid; family |= kind == PieceKind.Parent || kind == PieceKind.Child; spore |= kind == PieceKind.Spore;
                }
                if (squid && introduced.Add(TutorialTopic.Squid)) topics.Add(TutorialTopic.Squid);
                if (family && introduced.Add(TutorialTopic.Family)) topics.Add(TutorialTopic.Family);
                if (spore && introduced.Add(TutorialTopic.Spore)) topics.Add(TutorialTopic.Spore);
                if (definition.HasInflux && introduced.Add(TutorialTopic.Influx)) topics.Add(TutorialTopic.Influx);
                if (topics.Count > 0) entries.Add(new LevelTutorialGuide(definition.Number, topics.ToArray()));
            }
            catalog.Configure(entries.ToArray()); EditorUtility.SetDirty(catalog); return catalog;
        }
    }
}
