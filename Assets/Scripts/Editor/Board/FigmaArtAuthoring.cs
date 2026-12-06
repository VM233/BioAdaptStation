using System;
using System.IO;
using System.Linq;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace BioAdaptStation.Editor
{
    public static class FigmaArtAuthoring
    {
        const string Images = "Assets/GameResources/Images";
        const string Materials = "Assets/GameResources/Materials/Board";
        const string Prefabs = "Assets/GameResources/Prefabs/UI/Board";
        public const string CatalogPath = "Assets/GameResources/Configurations/Art/Passenger Art Catalog.asset";

        [MenuItem("Bio Adapt Station/Apply Figma Artwork")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Apply artwork in Edit Mode.");
            ImportTextures();
            CreateCatalog();
            CreateMaterial();
            var piecePath = Prefabs + "/Organism.prefab";
            var piece = PrefabUtility.LoadPrefabContents(piecePath);
            try
            {
                ConfigurePiece(piece);
                var view = piece.GetComponent<PieceView>();
                view.Configure(piece.GetComponentInChildren<PassengerArtView>(),
                    piece.transform.Find("Action Pips").GetComponent<OrganicGraphic>(),
                    piece.transform.Find("Family Mark").GetComponent<OrganicGraphic>(),
                    piece.transform.Find("Horizontal Adaptation").GetComponent<OrganicGraphic>(),
                    piece.transform.Find("Vertical Adaptation").GetComponent<OrganicGraphic>());
                PrefabUtility.SaveAsPrefabAsset(piece, piecePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(piece); }
            var modulePath = Prefabs + "/Board Module.prefab";
            var module = PrefabUtility.LoadPrefabContents(modulePath);
            try
            {
                ConfigureModule(module);
                PrefabUtility.SaveAsPrefabAsset(module, modulePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(module); }
            PackPassengers();
            AssetDatabase.SaveAssets();
            Debug.Log("BIOADAPT_FIGMA_ART_APPLIED");
        }

        [MenuItem("Bio Adapt Station/Apply Updated Screen Artwork")]
        public static void ApplyScreenArtwork()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Apply artwork in Edit Mode.");
            ImportTextures(Images + "/UI");
            var icon = Required<Texture2D>(Images + "/UI/Home/Application Icon.png");
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon }, IconKind.Any);
            StationPrefabAuthoring.UpdateComposition();
        }

        static void ImportTextures(string root = Images)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.spritePivot = Vector2.one * .5f;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = Vector2.one * .5f;
                importer.SetTextureSettings(settings);
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                importer.isReadable = false;
                importer.textureCompression = path.Contains("/Passengers/") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        static void CreateCatalog()
        {
            EnsureFolder("Assets/GameResources/Configurations/Art");
            var catalog = AssetDatabase.LoadAssetAtPath<PassengerArtCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PassengerArtCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Configure(new[]
            {
                new PassengerArtwork(PieceKind.RoundPassenger, Passenger("Penguin Body"), Passenger("Penguin Head")),
                new PassengerArtwork(PieceKind.AngularPassenger, Passenger("Cow Body"), Passenger("Cow Head")),
                new PassengerArtwork(PieceKind.Factor, Passenger("Adaptation Factor")),
                new PassengerArtwork(PieceKind.Adapted, Passenger("Adapted Passenger")),
                new PassengerArtwork(PieceKind.Parent, Passenger("Parent Together"), separated: Passenger("Parent Separated")),
                new PassengerArtwork(PieceKind.Child, Passenger("Child Together"), separated: Passenger("Child Separated")),
                new PassengerArtwork(PieceKind.Squid, Passenger("Squid Body"), Passenger("Squid Head")),
                new PassengerArtwork(PieceKind.Spore, Passenger("Spore Body"), Passenger("Spore Head"))
            }, Passenger("Spore Infection"), Sprite("Environment/Cell"));
            EditorUtility.SetDirty(catalog);
        }

        static void CreateMaterial()
        {
            var shader = Shader.Find("BioAdaptStation/Sprite Art");
            if (shader == null) throw new InvalidOperationException("Sprite Art shader has not imported.");
            var path = Materials + "/Sprite Art.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(new Material(shader), path);
            else { material.shader = shader; EditorUtility.SetDirty(material); }
        }

        public static PassengerArtView ConfigurePiece(GameObject piece)
        {
            var catalog = Required<PassengerArtCatalog>(CatalogPath);
            var material = Required<Material>(Materials + "/Sprite Art.mat");
            var previous = piece.transform.Find("Body");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var root = Rect("Passenger Artwork", piece.transform, Vector2.zero);
            Stretch(root);
            root.SetAsFirstSibling();
            var body = Graphic("Body Layer", root, material);
            var head = Graphic("Head Layer", root, material);
            var spores = Graphic("Infection Layer", root, material);
            var artwork = root.GetComponent<PassengerArtView>();
            if (artwork == null) artwork = root.gameObject.AddComponent<PassengerArtView>();
            artwork.Configure(catalog, body, head, spores);
            return artwork;
        }

        public static void ConfigureModule(GameObject module)
        {
            StationPrefabAuthoring.Prepare(module);
            var canvas = module.GetComponentInChildren<Canvas>(true);
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var board = module.GetComponentInChildren<BoardView>(true);
            var panel = (RectTransform)board.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(1, .5f);
            panel.anchoredPosition = new Vector2(-558, -3);
            panel.sizeDelta = Vector2.one * 1040;
            board.Grid.sizeDelta = Vector2.one * 916;
            board.Grid.anchoredPosition = Vector2.zero;
            foreach (string name in new[] { "Cell Plates", "Organisms", "Reactions" })
                Stretch((RectTransform)board.Grid.Find(name));
            board.Grid.Find("Organisms").GetComponent<RectMask2D>().padding = Vector4.one * -18;
            var frame = board.transform.Find("Hand Drawn Frame").GetComponent<OrganicGraphic>();
            frame.rectTransform.sizeDelta = Vector2.one * 1010;
            frame.color = new Color(.11f, .45f, .65f, .55f);
            var cursor = board.transform.Find("Grid/Exchange Frame").GetComponent<OrganicGraphic>();
            cursor.color = new Color(.72f, 1, .34f);
            board.ConfigureArtwork(Required<PassengerArtCatalog>(CatalogPath), Required<Material>(Materials + "/Sprite Art.mat"));
            ConfigureScenery(canvas.transform, module.GetComponent<GameController>());
            ConfigureResults(module);
            StationAudioAuthoring.Configure(module);
            StationInterfaceAuthoring.Configure(module);
            StationPrefabAuthoring.Compose(module);
        }

        static void ConfigureScenery(Transform canvas, GameController game)
        {
            var background = Image("Station Backdrop", canvas, Sprite("Environment/Starfield"));
            Stretch(background.rectTransform);
            background.transform.SetAsFirstSibling();
            var scene = Rect("Station Scenery", canvas, new Vector2(1920, 1080));
            Stretch(scene);
            scene.SetSiblingIndex(1);
            var planet = Place("Large Planet", scene, "Environment/Large Planet", new Rect(1829, 954, 2011, 1206)).rectTransform;
            planet.anchorMin = planet.anchorMax = planet.pivot = new Vector2(1, 0); planet.anchoredPosition = Vector2.zero;
            var medium = Place("Medium Planet", scene, "Environment/Medium Planet", new Rect(3238, 36, 578, 594)).rectTransform;
            medium.anchorMin = medium.anchorMax = medium.pivot = new Vector2(1, 1); medium.anchoredPosition = new Vector2(-12, -18);
            var small = Place("Small Planet", scene, "Environment/Small Planet", new Rect(1423, 951, 505, 462)).rectTransform;
            small.anchorMin = small.anchorMax = new Vector2(1, .5f); small.pivot = Vector2.one * .5f; small.anchoredPosition = new Vector2(-1082.25f, -51);
            var cables = Place("Neon Cables", scene, "Environment/Neon Cables", new Rect(0, 0, 1326, 2160)).rectTransform;
            cables.anchorMin = cables.anchorMax = cables.pivot = new Vector2(0, .5f); cables.anchoredPosition = Vector2.zero;
            var ui = Rect("Station Interface", canvas, Vector2.zero); Stretch(ui);
            var hud = Rect("Status HUD", ui, new Vector2(700, 1080));
            hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(0, .5f); hud.anchoredPosition = Vector2.zero;
            foreach (string name in new[] { "Upper Monitor", "Action Monitor", "Television Broadcast", "Television Frame", "Battery Artwork" })
                StationPrefabAuthoring.Relocate(scene, name, hud);
            Place("Upper Monitor", hud, "Environment/Upper Monitor", new Rect(180, 149, 1044, 557));
            Place("Action Monitor", hud, "Environment/Action Monitor", new Rect(262, 733, 895, 366));
            var television = Place("Television Broadcast", hud, "Animations/Television/Television 0000", new Rect(80, 1164, 1226, 726));
            var player = television.GetComponent<SpriteSequencePlayer>();
            if (player == null) player = television.gameObject.AddComponent<SpriteSequencePlayer>();
            int[] frames = { 0, 1, 2, 3, 4, 4, 6, 7, 8, 9, 10, 10 };
            player.Configure(game, television, frames.Select(index => Sprite("Animations/Television/Television " + index.ToString("0000"))).ToArray());
            Place("Television Frame", hud, "Environment/Television Frame", new Rect(15, 1110, 1371, 1011));
            Place("Battery Artwork", hud, "Environment/Battery", new Rect(267, 455, 633, 102));
        }

        public static void ConfigureResults(GameObject module)
        {
            var canvas = module.GetComponentInChildren<Canvas>(true).transform;
            var ui = Rect("Station Interface", canvas, Vector2.zero); Stretch(ui);
            StationPrefabAuthoring.Relocate(canvas, "Temporary Results", ui);
            var surface = Rect("Temporary Results", ui, Vector2.zero);
            Stretch(surface);
            surface.SetAsLastSibling();
            var fade = surface.GetComponent<CanvasGroup>();
            if (fade == null) fade = surface.gameObject.AddComponent<CanvasGroup>();
            var dimmer = Image("Board Dimmer", surface, null);
            Stretch(dimmer.rectTransform);
            dimmer.color = new Color(.005f, .013f, .022f, .76f);
            dimmer.raycastTarget = true;
            var card = Rect("Result Card", surface, new Vector2(1920, 1080));
            foreach (string obsolete in new[] { "Result Frame", "Result Mark", "Result Action" })
            {
                var previous = card.Find(obsolete);
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            }
            var backdrop = Place("Backdrop", card, "UI/Results/Victory Paper", new Rect(1049, 608, 1712, 965));
            var characters = Place("Characters", card, "UI/Results/Victory Characters", new Rect(1290, 443, 1317, 1119));
            Place("Border", card, "UI/Results/Result Border", new Rect(1047, 605, 1720, 971));
            var celebration = Place("Celebration", card, "UI/Results/Celebration", new Rect(1130, 274, 1702, 696));
            var action = Place("Action Button", card, "UI/Results/Result Action Plate", new Rect(1307, 1604, 1156, 205));
            action.rectTransform.pivot = Vector2.one * .5f;
            action.rectTransform.anchoredPosition += new Vector2(action.rectTransform.sizeDelta.x, -action.rectTransform.sizeDelta.y) * .5f;
            backdrop.transform.SetAsFirstSibling();
            card.Find("Border").SetSiblingIndex(1);
            celebration.transform.SetSiblingIndex(2);
            characters.transform.SetSiblingIndex(3);
            action.transform.SetAsLastSibling();
            action.raycastTarget = true;
            var icon = Image("Action Icon", action.transform, Sprite("UI/Icons/Next Level"));
            icon.rectTransform.sizeDelta = new Vector2(140, 68);
            icon.preserveAspect = true;
            var button = action.GetComponent<Button>();
            if (button == null) button = action.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.76f, 1, .3f);
            colors.pressedColor = new Color(.48f, .75f, .16f);
            button.colors = colors;
            var artwork = card.GetComponent<ResultArtwork>();
            if (artwork == null) artwork = card.gameObject.AddComponent<ResultArtwork>();
            var failure = Place("Failure Hint", card, "UI/Results/Move Limit Failure", new Rect(1040, 400, 792, 429));
            failure.transform.SetAsLastSibling(); failure.gameObject.SetActive(false);
            artwork.Configure(backdrop, characters, celebration, icon, Sprite("UI/Results/Victory Paper"), Sprite("UI/Results/Defeat Backdrop"),
                Sprite("UI/Results/Victory Characters"), Sprite("UI/Results/Defeat Characters"), Sprite("UI/Icons/Next Level"), Sprite("UI/Icons/Restart"));
            artwork.ConfigureFailure(failure, Sprite("UI/Results/Move Limit Failure"), Sprite("UI/Results/Child Lost Failure"));
            var result = module.GetComponent<TemporaryResultPanel>();
            if (result == null) result = module.AddComponent<TemporaryResultPanel>();
            result.Configure(module.GetComponent<GameController>(), surface.gameObject, card, fade, artwork, button);
        }

        static void PackPassengers()
        {
            EnsureFolder("Assets/GameResources/Atlases");
            const string path = "Assets/GameResources/Atlases/Passengers.spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, path); }
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { padding = 4, enableRotation = false, enableTightPacking = false });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            atlas.SetIncludeInBuild(true);
            atlas.Remove(atlas.GetPackables());
            atlas.Add(new UnityEngine.Object[] { Required<DefaultAsset>(Images + "/Passengers") });
            EditorUtility.SetDirty(atlas);
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
        }

        static Sprite Passenger(string name) => Sprite("Passengers/" + name);
        static Sprite Sprite(string path) => Required<Sprite>(Images + "/" + path + ".png");

        static T Required<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Missing artwork asset: " + path);
            return asset;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            if (name != "Press Visual" && parent.GetComponent<Button>() != null && parent.Find("Press Visual") != null) parent = parent.Find("Press Visual");
            var previous = parent.Find(name);
            var rect = previous == null ? (RectTransform)new GameObject(name, typeof(RectTransform)).transform : (RectTransform)previous;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        static Image Image(string name, Transform parent, Sprite sprite)
        {
            var rect = Rect(name, parent, Vector2.zero);
            var image = rect.GetComponent<Image>();
            if (image == null) image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            return image;
        }

        static Image Place(string name, Transform parent, string sprite, Rect sourcePixels)
        {
            var image = Image(name, parent, Sprite(sprite));
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0, 1);
            image.rectTransform.anchoredPosition = new Vector2(sourcePixels.x, -sourcePixels.y) * .5f;
            image.rectTransform.sizeDelta = sourcePixels.size * .5f;
            return image;
        }

        static SpriteGraphic Graphic(string name, Transform parent, Material material)
        {
            var rect = Rect(name, parent, Vector2.zero);
            Stretch(rect);
            var graphic = rect.GetComponent<SpriteGraphic>();
            if (graphic == null) graphic = rect.gameObject.AddComponent<SpriteGraphic>();
            graphic.material = material;
            graphic.raycastTarget = false;
            return graphic;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
