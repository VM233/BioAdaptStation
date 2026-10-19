using System;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BioAdaptStation.Editor.StationInterfaceAuthoring;
using Object = UnityEngine.Object;

namespace BioAdaptStation.Editor
{
    public static class StationArtworkScreensAuthoring
    {
        const string Images = "Assets/GameResources/Images/UI/";

        internal static RectTransform Home(Transform parent, out Button entry, out Text prompt, out StationHomeMenu view, out StationWindowActions actions)
        {
            var home = Rect("Home Screen", parent, Vector2.zero); Stretch(home);
            var background = Picture("Home Background", home, "UI/Home/Home Background"); Stretch(background.rectTransform);
            var cover = background.GetComponent<AspectRatioFitter>(); if (cover == null) cover = background.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; cover.aspectRatio = 16f / 9;
            background.transform.SetAsFirstSibling();
            entry = Button("Start Game", home, Vector2.zero); Stretch((RectTransform)entry.transform); entry.GetComponent<Image>().color = Color.clear;
            entry.transform.SetSiblingIndex(1);
            var layout = Rect("Home Composition", home, new Vector2(1920, 1080));
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(1, .5f); layout.anchoredPosition = Vector2.zero;
            var title = Picture("Home Title", layout, "UI/Home/Home Title");
            title.rectTransform.sizeDelta = new Vector2(720, 720 * 540f / 1453);
            Position(title.transform, new Vector2(1485, 410)); title.transform.localRotation = Quaternion.identity;
            var choices = Rect("Work Menu", layout, new Vector2(1920, 1080));
            var fresh = ArtworkButton("New Work", choices, "Home/New Game", new Vector2(1490, 650));
            var resume = ArtworkButton("Resume Work", choices, "Home/Resume", new Vector2(1480, 800));
            var exit = ArtworkButton("Exit Game", choices, "Home/Exit", new Vector2(1465, 950));
            resume.interactable = false;
            StationPrefabAuthoring.Relocate(layout, "Start Prompt", home);
            prompt = Label("Start Prompt", home, "按任意键开始", 48, Color.white, new Vector2(470, 80));
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = prompt.rectTransform.pivot = new Vector2(1, 0);
            prompt.rectTransform.anchoredPosition = new Vector2(-48, 24);
            var pulse = prompt.GetComponent<HomePromptPulse>(); if (pulse == null) pulse = prompt.gameObject.AddComponent<HomePromptPulse>(); pulse.Configure(prompt);
            view = home.GetComponent<StationHomeMenu>(); if (view == null) view = home.gameObject.AddComponent<StationHomeMenu>();
            view.Configure(choices.gameObject, entry.gameObject, prompt.gameObject, resume);
            actions = Actions(home, new[] { fresh, resume, exit }, new[] { StationWindowCommand.NewGame, StationWindowCommand.ResumeGame, StationWindowCommand.Quit });
            choices.gameObject.SetActive(false);
            return home;
        }

        static Button ArtworkButton(string name, Transform parent, string path, Vector2 center)
        {
            var button = Button(name, parent, new Vector2(470, 136)); Position(button.transform, center);
            button.GetComponent<Image>().color = Color.clear;
            var art = Picture("Artwork", button.transform, "UI/" + path);
            art.rectTransform.sizeDelta = new Vector2(470, 200); art.preserveAspect = true;
            button.targetGraphic = art;
            var colors = button.colors; colors.highlightedColor = new Color(.9f, 1, .7f); colors.pressedColor = new Color(.65f, .9f, .35f);
            colors.disabledColor = new Color(.55f, .62f, .55f, .48f); button.colors = colors;
            return button;
        }

        internal static RectTransform Tutorial(Transform parent, out StationTutorial guide, out Button next, out Image illustration, out StationWindowActions actions)
        {
            var tutorial = Modal("Tutorial Screen", parent, out var panel, new Vector2(1920, 1080));
            foreach (string name in new[] { "Tutorial Paper", "Instruction", "Controls", "Next Page", "Previous Page", "Close Tutorial", "Page Count", "Example 0", "Example 1", "Example 2" })
            {
                var obsolete = panel.Find(name); if (obsolete != null) Object.DestroyImmediate(obsolete.gameObject);
            }
            illustration = Picture("Tutorial Artwork", panel, "UI/Tutorial/Movement"); Stretch(illustration.rectTransform);
            illustration.preserveAspect = true;
            next = Button("Next Page", panel, new Vector2(405, 125)); Position(next.transform, new Vector2(520, 650));
            next.GetComponent<Image>().color = Color.clear;
            var previous = Button("Previous Page", panel, new Vector2(100, 100)); Position(previous.transform, new Vector2(150, 540));
            previous.GetComponent<Image>().color = Color.clear;
            var back = Picture("Artwork", previous.transform, "UI/Icons/Previous Page"); back.rectTransform.sizeDelta = new Vector2(77, 74); back.preserveAspect = true;
            var backArrow = Picture("Arrow", previous.transform, "UI/Icons/Next Level");
            backArrow.rectTransform.sizeDelta = new Vector2(50, 25); backArrow.transform.localRotation = Quaternion.Euler(0, 0, 180); backArrow.preserveAspect = true;
            previous.targetGraphic = backArrow;
            var close = TextButton("Close Tutorial", panel, "×", Vector2.zero, new Vector2(68, 68)); Position(close.transform, new Vector2(1785, 120));
            actions = Actions(tutorial, new[] { close }, new[] { StationWindowCommand.Close });
            var sprites = new Sprite[Enum.GetValues(typeof(TutorialTopic)).Length];
            foreach (TutorialTopic topic in Enum.GetValues(typeof(TutorialTopic))) sprites[(int)topic] = Sprite("Tutorial/" + topic);
            guide = tutorial.GetComponent<StationTutorial>(); if (guide == null) guide = tutorial.gameObject.AddComponent<StationTutorial>();
            guide.Configure(illustration, sprites, next, previous);
            return tutorial;
        }

        internal static StationIllustrationSequence Sequence(string name, Transform parent, string[] names, bool timed = false)
        {
            var root = Rect(name, parent, Vector2.zero); Stretch(root);
            var black = Picture("Backdrop", root, null); Stretch(black.rectTransform); black.color = new Color(.01f, .02f, .03f, 1); black.raycastTarget = true;
            var panel = Rect("Illustration Canvas", root, new Vector2(1920, 1080));
            var picture = Picture("Illustration", panel, "UI/Story/" + names[0]); Stretch(picture.rectTransform);
            var outgoing = Picture("Outgoing Illustration", panel, "UI/Story/" + names[0]); Stretch(outgoing.rectTransform); outgoing.color = Color.clear;
            var next = SequenceButton("Next Illustration", panel, new Vector2(1810, 1035), false);
            var previous = SequenceButton("Previous Illustration", panel, new Vector2(110, 1035), true);
            previous.gameObject.SetActive(false);
            var sprites = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++) sprites[i] = Sprite("Story/" + names[i]);
            var player = root.GetComponent<StationIllustrationSequence>(); if (player == null) player = root.gameObject.AddComponent<StationIllustrationSequence>();
            player.Configure(picture, outgoing, sprites, next, previous, timed);
            return player;
        }

        static Button SequenceButton(string name, Transform parent, Vector2 position, bool backward)
        {
            var button = Button(name, parent, new Vector2(120, 68)); Position(button.transform, position); button.GetComponent<Image>().color = Color.clear;
            var plate = Picture("Plate", button.transform, "UI/Icons/Previous Page"); plate.rectTransform.sizeDelta = new Vector2(76, 74); plate.preserveAspect = true;
            var icon = Picture("Icon", button.transform, "UI/Icons/Next Level"); icon.rectTransform.sizeDelta = new Vector2(54, 27); icon.preserveAspect = true;
            icon.transform.localRotation = Quaternion.Euler(0, 0, backward ? 180 : 0);
            button.targetGraphic = icon; return button;
        }

        static Sprite Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Images + path + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing screen artwork: " + path);
            return sprite;
        }
    }
}
