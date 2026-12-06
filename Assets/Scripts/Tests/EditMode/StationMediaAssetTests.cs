using System.Linq;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Tests
{
    public sealed class StationMediaAssetTests
    {
        const string Root = "Assets/GameResources/";

        [Test]
        public void MusicStreamsAndTheTutorialCueIsPreloadedWithTheCorrectMappings()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StationAudioCatalog>(Root + "Configurations/Audio/Station Audio.asset");
            Assert.That(catalog, Is.Not.Null);
            string[] names = { "Home", "Story", "Levels 01-05", "Levels 06-09" };
            for (int index = 0; index < names.Length; index++)
            {
                var clip = catalog.MusicFor((StationMusicContext)index);
                Assert.That(clip, Is.Not.Null); Assert.That(clip.name, Is.EqualTo(names[index]));
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
                Assert.That(importer.defaultSampleSettings.preloadAudioData, Is.False);
                Assert.That(clip.length, Is.GreaterThan(100));
            }
            var cue = catalog.TutorialOpen;
            Assert.That(cue.name, Is.EqualTo("Tutorial Open")); Assert.That(cue.length, Is.EqualTo(2).Within(.01f));
            var cueImporter = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(cue));
            Assert.That(cueImporter.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(cueImporter.defaultSampleSettings.preloadAudioData, Is.True);
        }

        [Test]
        public void TheShippedTypefaceIsEmbeddedAndEverySerializedLabelUsesIt()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/LeeFont MengHei.ttf");
            Assert.That(font, Is.Not.Null);
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(font));
            Assert.That(importer.includeFontData, Is.True); Assert.That(importer.fontTextureCase, Is.EqualTo(FontTextureCase.Dynamic));
            var module = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/UI/Board/Board Module.prefab");
            Assert.That(module.GetComponentInChildren<StationTypography>().Font, Is.EqualTo(font));
            var labels = module.GetComponentsInChildren<Text>(true); Assert.That(labels.Length, Is.GreaterThan(10));
            foreach (var label in labels)
            {
                Assert.That(label.font, Is.EqualTo(font), label.name);
                Assert.That(label.fontStyle, Is.EqualTo(FontStyle.Normal), label.name);
            }
            foreach (char character in string.Concat(labels.Select(label => label.text)).Distinct().Where(c => !char.IsWhiteSpace(c)))
                Assert.That(font.HasCharacter(character), Is.True, "Missing glyph: " + character);
        }
    }
}
