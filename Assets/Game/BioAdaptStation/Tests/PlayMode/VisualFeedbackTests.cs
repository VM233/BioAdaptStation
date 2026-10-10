using System.Collections;
using System.Collections.Generic;
using System.IO;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BioAdaptStation.Tests
{
    public sealed class VisualFeedbackTests
    {
        GameController game;
        readonly List<Object> fixtures = new List<Object>();
        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var fixture in fixtures) Object.Destroy(fixture);
            fixtures.Clear(); yield return null;
        }
        [UnityTest]
        public IEnumerator AdaptedPiecesStayBrighterAndMarkedAfterTheReactionEnds()
        {
            var cell = new CellPosition(2, 0); var view = FindPiece(game.Snapshot.GetPiece(cell).Id);
            yield return new WaitForSecondsRealtime(.5f);
            var normal = Render("feedback-normal");
            float normalBody = Luminance(normal, view, new Vector2(0, .18f));
            float normalMarker = Luminance(normal, view, new Vector2(.63f, .57f));
            Object.Destroy(normal);
            Assert.That(game.TrySwap(new CellPosition(2, 2), new CellPosition(3, 2)), Is.True);
            yield return Settled(); yield return new WaitForSecondsRealtime(1);
            Assert.That(game.Snapshot.GetPiece(cell).IsAdapted, Is.True);
            var adapted = Render("feedback-adapted");
            Assert.That(Luminance(adapted, view, new Vector2(0, .18f)) - normalBody, Is.GreaterThan(.2f));
            Assert.That(Luminance(adapted, view, new Vector2(.63f, .57f)) - normalMarker, Is.GreaterThan(.2f));
            Object.Destroy(adapted);
        }
        [UnityTest]
        public IEnumerator NewInfectionsFlashFreezeOnPauseAndKeepTheirDarkBodyAndRing()
        {
            var level = ScriptableObject.CreateInstance<LevelAsset>(); var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            fixtures.Add(level); fixtures.Add(catalog);
            level.Configure(1, "Infection feedback", "", new[] { "111", "111", "111" }, new[] { "S S S", "S R S", "S S S" }, false);
            catalog.Configure(new[] { level }); game.Configure(catalog, game.BoardView, game.GetComponent<BoardAudioFeedback>()); game.StartLevel(1);
            var target = new CellPosition(0, 2); var view = FindPiece(game.Snapshot.GetPiece(target).Id);
            for (int i = 0; i < 2; i++) { Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True); yield return Settled(); }
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True);
            float limit = Time.realtimeSinceStartup + 5;
            while (game.Snapshot.GetPiece(target).Kind != PieceKind.Spore && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(game.Snapshot.GetPiece(target).Kind, Is.EqualTo(PieceKind.Spore));
            yield return new WaitForSecondsRealtime(.16f); game.SetPaused(true);
            var flash = Render("feedback-infection-flash");
            float flashBody = Luminance(flash, view, new Vector2(0, .18f));
            var position = view.transform.localPosition; var scale = view.transform.localScale;
            yield return new WaitForSecondsRealtime(.3f);
            var frozen = Render("feedback-infection-paused");
            Assert.That(Luminance(frozen, view, new Vector2(0, .18f)), Is.EqualTo(flashBody).Within(.002f));
            Assert.That(view.transform.localPosition, Is.EqualTo(position)); Assert.That(view.transform.localScale, Is.EqualTo(scale));
            Object.Destroy(flash); Object.Destroy(frozen);
            game.SetPaused(false); yield return Settled(); yield return new WaitForSecondsRealtime(1);
            var infected = Render("feedback-infected");
            Assert.That(flashBody - Luminance(infected, view, new Vector2(0, .18f)), Is.GreaterThan(.25f));
            float ring = 0;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2 / 64;
                ring = Mathf.Max(ring, Luminance(infected, view, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .67f));
            }
            Assert.That(ring, Is.GreaterThan(.75f)); Object.Destroy(infected);
        }
        PieceView FindPiece(int id)
        {
            foreach (var view in game.BoardView.GetComponentsInChildren<PieceView>()) if (view.PieceId == id) return view;
            Assert.Fail("Missing rendered organism " + id); return null;
        }
        IEnumerator Settled()
        {
            float limit = Time.realtimeSinceStartup + 12;
            while (game.IsBusy && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(game.IsBusy, Is.False); yield return null;
        }
        static float Luminance(Texture2D image, PieceView view, Vector2 local)
        {
            var rect = (RectTransform)view.transform;
            var viewport = Camera.main.WorldToViewportPoint(rect.TransformPoint(local * rect.rect.width * .5f));
            int x = Mathf.RoundToInt(viewport.x * image.width), y = Mathf.RoundToInt(viewport.y * image.height);
            float result = 0;
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) result += image.GetPixel(x + dx, y + dy).grayscale;
            return result / 9;
        }
        static Texture2D Render(string name)
        {
            Canvas.ForceUpdateCanvases(); var camera = Camera.main; var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24); var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                Directory.CreateDirectory("Logs/BioAdaptAcceptance"); File.WriteAllBytes("Logs/BioAdaptAcceptance/" + name + ".png", image.EncodeToPNG());
                return image;
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = previousActive; target.Release(); Object.Destroy(target); }
        }
    }
}
