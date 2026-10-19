using System.Collections;
using System.IO;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BioAdaptStation.Tests
{
    public sealed class BoardFrameMotionTests
    {
        GameController game;
        BoardFrameMotion motion;
        RectTransform board;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign"); motion = game.GetComponentInChildren<BoardFrameMotion>();
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            game.GetComponent<StationScreenFlow>().StartGame(false);
            Assert.That(motion, Is.Not.Null);
            game.GetComponentInChildren<BoardAmbientMotion>().enabled = false;
            board = (RectTransform)game.BoardView.transform; game.BoardView.Grid.gameObject.SetActive(false);
            game.GetComponentInChildren<BoardFrameMotion>().GetComponent<OrganicGraphic>().color = Color.white;
            var canvas = game.GetComponentInChildren<Canvas>().transform;
            canvas.Find("Station Backdrop").gameObject.SetActive(false);
            canvas.Find("Station Scenery").gameObject.SetActive(false);
            canvas.Find("Station Interface").gameObject.SetActive(false);
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (game != null) game.gameObject.SetActive(false);
            yield return null;
        }
        [UnityTest]
        public IEnumerator AllFourEdgesDeformWhileTheBoardTransformStaysFixed()
        {
            var position = board.anchoredPosition; var scale = board.localScale; var rotation = board.localRotation;
            var first = Render("frame-outline-first"); var firstContour = Contour(first); Object.Destroy(first);
            yield return new WaitForSecondsRealtime(.7f);
            var second = Render("frame-outline-second"); var secondContour = Contour(second); Object.Destroy(second);
            Assert.That(MeanDifference(firstContour, secondContour), Is.GreaterThan(1.5f));
            for (int side = 0; side < 4; side++) Assert.That(MaxDifference(firstContour, secondContour, side), Is.GreaterThanOrEqualTo(3), "Static edge " + side);
            Assert.That(board.anchoredPosition, Is.EqualTo(position)); Assert.That(board.localScale, Is.EqualTo(scale)); Assert.That(board.localRotation, Is.EqualTo(rotation));
            Assert.That(game.Snapshot.Moves, Is.Zero);
        }
        [UnityTest]
        public IEnumerator PauseFreezesTheRenderedOutlineAndResumeRestartsIt()
        {
            yield return new WaitForSecondsRealtime(.3f); game.SetPaused(true);
            var first = Render("frame-paused-first"); var firstContour = Contour(first); var pixels = first.GetPixels32(); Object.Destroy(first);
            yield return new WaitForSecondsRealtime(.35f);
            var frozen = Render("frame-paused-second"); CollectionAssert.AreEqual(firstContour, Contour(frozen)); CollectionAssert.AreEqual(pixels, frozen.GetPixels32()); Object.Destroy(frozen);
            game.SetPaused(false); yield return new WaitForSecondsRealtime(.5f);
            var resumed = Render("frame-resumed"); Assert.That(MeanDifference(firstContour, Contour(resumed)), Is.GreaterThan(1)); Object.Destroy(resumed);
            Assert.That(game.Snapshot.Moves, Is.Zero);
        }
        [UnityTest]
        public IEnumerator SwappingBouncesTheOutlineAndRestartClearsTheOldImpulse()
        {
            Assert.That(game.TrySwap(new CellPosition(1, 2), new CellPosition(2, 2)), Is.True);
            yield return new WaitForSecondsRealtime(.1f); game.SetPaused(true);
            var pulsed = Render("frame-swap-pulse"); var pulsedContour = Contour(pulsed); Object.Destroy(pulsed);
            motion.enabled = false;
            var resting = Render("frame-swap-same-clock-rest"); Assert.That(MeanDifference(pulsedContour, Contour(resting)), Is.GreaterThan(1.5f)); Object.Destroy(resting);
            motion.enabled = true; game.RestartLevel(); game.SetPaused(true);
            var restarted = Render("frame-restarted"); var restartedContour = Contour(restarted); Object.Destroy(restarted);
            motion.enabled = false;
            yield return new WaitForSecondsRealtime(.35f);
            var cleared = Render("frame-restart-cleared"); CollectionAssert.AreEqual(restartedContour, Contour(cleared)); Object.Destroy(cleared);
            Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False);
        }
        [UnityTest]
        public IEnumerator SwitchingLevelsFromASnapshotCallbackDoesNotReviveAnOldImpulse()
        {
            motion.enabled = false;
            System.Action<SessionSnapshot> switchLevel = snapshot => { if (snapshot.LevelNumber == 1 && snapshot.Moves > 0) game.StartLevel(2); };
            game.SnapshotChanged += switchLevel; motion.enabled = true;
            try
            {
                Assert.That(game.TrySwap(new CellPosition(1, 2), new CellPosition(2, 2)), Is.True);
                yield return new WaitForSecondsRealtime(.1f); game.SetPaused(true);
                Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False);
                var active = Render("frame-callback-next-level"); var activeContour = Contour(active); Object.Destroy(active);
                motion.enabled = false;
                var resting = Render("frame-callback-same-clock-rest"); CollectionAssert.AreEqual(activeContour, Contour(resting)); Object.Destroy(resting);
            }
            finally { game.SnapshotChanged -= switchLevel; }
        }
        int[] Contour(Texture2D image)
        {
            const int samples = 41; var result = new int[samples * 4];
            var center = Camera.main.WorldToViewportPoint(board.position);
            for (int i = 0; i < samples; i++)
            {
                int x = Mathf.RoundToInt(image.width * center.x) + (i - 20) * 10, y = Mathf.RoundToInt(image.height * center.y) + (i - 20) * 10;
                result[i] = FindBoundary(image, x, 0, 0, 1);
                result[samples + i] = FindBoundary(image, x, image.height - 1, 0, -1);
                result[samples * 2 + i] = FindBoundary(image, 0, y, 1, 0);
                result[samples * 3 + i] = FindBoundary(image, image.width - 1, y, -1, 0);
            }
            return result;
        }
        static int FindBoundary(Texture2D image, int x, int y, int dx, int dy)
        {
            int steps = 0;
            while (x >= 0 && x < image.width && y >= 0 && y < image.height)
            {
                if (image.GetPixel(x, y).grayscale > .22f) return steps;
                x += dx; y += dy; steps++;
            }
            Assert.Fail("Missing frame silhouette"); return -1;
        }
        static float MeanDifference(int[] first, int[] second)
        {
            float difference = 0;
            for (int i = 0; i < first.Length; i++) difference += Mathf.Abs(first[i] - second[i]);
            return difference / first.Length;
        }
        static int MaxDifference(int[] first, int[] second, int side)
        {
            int difference = 0;
            for (int i = side * 41; i < (side + 1) * 41; i++) difference = Mathf.Max(difference, Mathf.Abs(first[i] - second[i]));
            return difference;
        }
        static Texture2D Render(string name)
        {
            Canvas.ForceUpdateCanvases(); var camera = Camera.main; var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24); var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                Directory.CreateDirectory("Logs/BioAdaptAcceptance"); File.WriteAllBytes("Logs/BioAdaptAcceptance/" + name + ".png", image.EncodeToPNG()); return image;
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = previousActive; target.Release(); Object.Destroy(target); }
        }
    }
}
