using System.Collections;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BioAdaptStation.Tests
{
    public sealed class SelectionFeedbackTests
    {
        GameController game;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign");
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            game.GetComponent<StationScreenFlow>().StartGame(false);
        }

        [UnityTearDown]
        public IEnumerator Cleanup() { game.gameObject.SetActive(false); yield return null; }

        [UnityTest]
        public IEnumerator RestartAndLevelChangesPositionTheFrameBeforeAnImmediatePause()
        {
            game.SetSelection(new CellPosition(0, 0)); game.RotateSelection();
            yield return new WaitForSecondsRealtime(.3f);
            var frame = (RectTransform)game.BoardView.Grid.Find("Exchange Frame");
            for (int level = 1; level <= game.LevelCount; level++)
            {
                game.StartLevel(level); game.SetPaused(true);
                var center = (game.BoardView.Position(game.Selection) + game.BoardView.Position(game.Selection.Neighbor(game.SelectionDirection))) * .5f;
                float cell = game.BoardView.Grid.rect.width / game.Snapshot.Size;
                Assert.That(Vector2.Distance(frame.anchoredPosition, center), Is.LessThan(cell * .08f), "Level " + level);
                var position = frame.anchoredPosition; var size = frame.sizeDelta;
                yield return null;
                Assert.That(frame.anchoredPosition, Is.EqualTo(position)); Assert.That(frame.sizeDelta, Is.EqualTo(size));
            }
        }

        [UnityTest]
        public IEnumerator TheSelectionShaderDrawsAHollowFrameInBothOrientations()
        {
            game.SetPaused(true);
            var material = game.BoardView.Grid.Find("Exchange Frame").GetComponent<OrganicGraphic>().material;
            foreach (var size in new[] { new Vector2Int(256, 128), new Vector2Int(128, 256) })
            {
                var root = new GameObject("Selection Render Fixture");
                var target = new RenderTexture(size.x, size.y, 24);
                var image = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                try
                {
                    var camera = root.AddComponent<Camera>(); camera.transform.position = new Vector3(10000, 10000, -100);
                    camera.orthographic = true; camera.orthographicSize = size.y * .5f; camera.cullingMask = 1 << 31;
                    camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.targetTexture = target;
                    var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)); canvasObject.layer = 31;
                    canvasObject.transform.SetParent(root.transform, false); canvasObject.transform.position = new Vector3(10000, 10000, 0);
                    var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
                    canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
                    ((RectTransform)canvas.transform).sizeDelta = new Vector2(size.x, size.y);
                    var graphicObject = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(OrganicGraphic));
                    graphicObject.layer = 31; graphicObject.transform.SetParent(canvas.transform, false);
                    var graphic = graphicObject.GetComponent<OrganicGraphic>(); graphic.material = material; graphic.color = new Color(.72f, 1, .34f);
                    graphic.rectTransform.sizeDelta = new Vector2(size.x - 8, size.y - 8);
                    graphic.SetData(new Vector4(2, 1, (float)(size.x - 8) / (size.y - 8), 0), new Vector4(.8f, 0, 0, 0));
                    Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); image.Apply();
                    Assert.That(image.GetPixel(size.x / 2, size.y / 2).g, Is.LessThan(.002f), "Interior must stay transparent.");
                    byte brightest = 0; foreach (var pixel in image.GetPixels32()) if (pixel.g > brightest) brightest = pixel.g;
                    Assert.That(brightest, Is.GreaterThan(100), "The border must remain visible.");
                }
                finally
                {
                    RenderTexture.active = previous; target.Release(); Object.Destroy(root); Object.Destroy(target); Object.Destroy(image);
                }
                yield return null;
            }
        }
    }
}
