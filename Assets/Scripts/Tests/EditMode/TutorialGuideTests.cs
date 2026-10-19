using BioAdaptStation.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Tests
{
    public sealed class TutorialGuideTests
    {
        [Test]
        public void EveryUiGraphicHasItsRequiredRendererAndEveryButtonKeepsASeparateVisual()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameResources/Prefabs/UI/Board/Board Module.prefab");
            foreach (var graphic in prefab.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.GetComponent<CanvasRenderer>(), Is.Not.Null, graphic.name);
            foreach (var button in prefab.GetComponentsInChildren<Button>(true))
            {
                var feedback = button.GetComponent<BioAdaptStation.Presentation.ElasticButtonFeedback>();
                Assert.That(feedback, Is.Not.Null, button.name); Assert.That(feedback.Visual, Is.Not.Null, button.name);
                Assert.That(feedback.Visual == button.transform, Is.False, button.name);
            }
        }

        [Test]
        public void TheNineLevelCampaignIntroducesEachMechanicAtItsFirstLevel()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TutorialGuideCatalog>("Assets/GameResources/Configurations/UI/Tutorial Guides.asset");
            Assert.That(catalog, Is.Not.Null);
            CollectionAssert.AreEqual(new[] { TutorialTopic.Movement, TutorialTopic.Exchange, TutorialTopic.Adaptation, TutorialTopic.Mission }, catalog.GetTopics(1));
            CollectionAssert.AreEqual(new[] { TutorialTopic.Squid }, catalog.GetTopics(2));
            CollectionAssert.AreEqual(new[] { TutorialTopic.Family }, catalog.GetTopics(3));
            CollectionAssert.AreEqual(new[] { TutorialTopic.Spore }, catalog.GetTopics(5));
            CollectionAssert.AreEqual(new[] { TutorialTopic.Influx }, catalog.GetTopics(7));
            foreach (int level in new[] { 4, 6, 8, 9 }) Assert.That(catalog.GetTopics(level), Is.Empty, "Level " + level);
        }
    }
}
