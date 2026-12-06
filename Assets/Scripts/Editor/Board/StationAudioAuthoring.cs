using System;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using UnityEditor;
using UnityEngine;

namespace BioAdaptStation.Editor
{
    public static class StationAudioAuthoring
    {
        public const string CatalogPath = "Assets/GameResources/Configurations/Audio/Station Audio.asset";
        public const string FontPath = "Assets/GameResources/Fonts/LeeFont MengHei.ttf";
        const string AudioRoot = "Assets/GameResources/Audios/";

        [MenuItem("Bio Adapt Station/Apply Sound and Typography")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Apply media in Edit Mode.");
            foreach (string name in new[] { "Home", "Story", "Levels 01-05", "Levels 06-09" }) ImportAudio("Music/" + name, true);
            ImportAudio("UI/Tutorial Open", false);
            var font = (TrueTypeFontImporter)AssetImporter.GetAtPath(FontPath);
            font.includeFontData = true; font.fontTextureCase = FontTextureCase.Dynamic; font.fontSize = 48; font.SaveAndReimport();
            StationPrefabAuthoring.UpdateComposition();
        }

        static void ImportAudio(string relative, bool music)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AudioRoot + relative + ".wav");
            if (importer == null) throw new InvalidOperationException("Missing station audio: " + relative);
            var sample = importer.defaultSampleSettings;
            sample.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = .85f;
            sample.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            sample.preloadAudioData = !music;
            importer.defaultSampleSettings = sample; importer.forceToMono = false;
            importer.loadInBackground = true; importer.SaveAndReimport();
        }

        public static void Configure(GameObject module)
        {
            EnsureFolder("Assets/GameResources/Configurations/Audio");
            var catalog = AssetDatabase.LoadAssetAtPath<StationAudioCatalog>(CatalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<StationAudioCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            catalog.Configure(Clip("Music/Home"), Clip("Music/Story"), Clip("Music/Levels 01-05"), Clip("Music/Levels 06-09"), Clip("UI/Tutorial Open"));
            EditorUtility.SetDirty(catalog);
            var existing = module.transform.Find("Station Audio");
            var root = existing != null ? existing.gameObject : new GameObject("Station Audio"); root.transform.SetParent(module.transform, false);
            var settings = Component<StationAudioSettings>(root);
            var music = Component<StationMusicPlayer>(root);
            var director = Component<StationAudioDirector>(root);
            music.Configure(settings, Source("Music A", root.transform, true), Source("Music B", root.transform, true));
            director.Configure(catalog, settings, music, Source("Tutorial Cue", root.transform, false));
            module.GetComponent<BoardAudioFeedback>().Configure(settings);
        }

        static AudioClip Clip(string relative)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + relative + ".wav");
            if (clip == null) throw new InvalidOperationException("Missing station audio: " + relative);
            return clip;
        }

        static AudioSource Source(string name, Transform parent, bool loop)
        {
            var existing = parent.Find(name);
            var root = existing != null ? existing.gameObject : new GameObject(name); root.transform.SetParent(parent, false);
            var source = Component<AudioSource>(root); source.playOnAwake = false; source.loop = loop;
            source.spatialBlend = 0; source.volume = 0; source.pitch = 1; source.priority = loop ? 128 : 64;
            return source;
        }
        static T Component<T>(GameObject target) where T : Component
        {
            var component = target.GetComponent<T>(); return component != null ? component : target.AddComponent<T>();
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/'); var parent = path.Substring(0, split);
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
