using System.Linq;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Tests
{
    public sealed class StationPrefabTests
    {
        const string Root = "Assets/GameResources/Prefabs/";
        const string Module = Root + "UI/Board/Board Module.prefab";

        [Test]
        public void TheCompositionReferencesIndependentPrefabsForEveryGraphic()
        {
            var module = AssetDatabase.LoadAssetAtPath<GameObject>(Module);
            var instances = module.GetComponentsInChildren<Transform>(true)
                .Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToArray();
            Assert.That(instances.Length, Is.EqualTo(11));
            foreach (var graphic in module.GetComponentsInChildren<Graphic>(true))
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(graphic.gameObject), Is.Not.EqualTo(Module), graphic.name);
            var binding = new SerializedObject(module.GetComponent<StationPresentationBinding>());
            foreach (string name in new[] { "game", "screens", "tutorial", "input", "ambientMotion", "frameMotion" })
                Assert.That(binding.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            var ui = module.GetComponentInChildren<Canvas>(true).transform.Find("Station Interface");
            Assert.That(ui.Find("Status HUD").GetSiblingIndex(), Is.LessThan(ui.Find("Home Screen").GetSiblingIndex()));
        }

        [Test]
        public void PresentationPrefabsDoNotReferenceTheGameHostOrPersistentWindowCallbacks()
        {
            var module = AssetDatabase.LoadAssetAtPath<GameObject>(Module);
            var paths = module.GetComponentsInChildren<Transform>(true)
                .Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                .Select(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Distinct();
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var button in prefab.GetComponentsInChildren<Button>(true))
                    Assert.That(button.onClick.GetPersistentEventCount(), Is.Zero, path + "/" + button.name);
                foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Assert.That(component, Is.Not.Null, path);
                    var property = new SerializedObject(component).GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var reference = property.objectReferenceValue;
                        Assert.That(reference is GameController || reference is StationScreenFlow, Is.False, path + ": " + property.propertyPath);
                    }
                }
            }
        }

        [TestCase(1920, 1080)]
        [TestCase(1440, 1080)]
        [TestCase(2560, 1080)]
        [TestCase(1080, 1920)]
        public void CornerArtworkAndHomePromptFollowTheActualViewport(int width, int height)
        {
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rect = (RectTransform)viewport.transform; rect.sizeDelta = new Vector2(width, height);
                var scenery = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Environment/Station Scenery.prefab"), rect);
                var home = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "UI/Home/Home Screen.prefab"), rect);
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4]; var planetCorners = new Vector3[4]; var promptCorners = new Vector3[4];
                rect.GetWorldCorners(corners);
                ((RectTransform)scenery.transform.Find("Large Planet")).GetWorldCorners(planetCorners);
                ((RectTransform)home.transform.Find("Start Prompt")).GetWorldCorners(promptCorners);
                Assert.That(Vector3.Distance(planetCorners[3], corners[3]), Is.LessThan(.05f));
                Assert.That(promptCorners[3].x, Is.EqualTo(corners[3].x - 48).Within(.05f));
                Assert.That(promptCorners[3].y, Is.EqualTo(corners[3].y + 24).Within(.05f));
            }
            finally { Object.DestroyImmediate(viewport); }
        }
    }
}
