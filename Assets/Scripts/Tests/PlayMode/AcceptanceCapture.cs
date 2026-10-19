using System.IO;
using UnityEngine;

namespace BioAdaptStation.Tests
{
    public static class AcceptanceCapture
    {
        public static void Save(string name)
        {
            Canvas.ForceUpdateCanvases(); var camera = Camera.main; var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24); var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                Directory.CreateDirectory("Logs/UIRefinement"); File.WriteAllBytes("Logs/UIRefinement/" + name + ".png", image.EncodeToPNG());
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = previousActive; target.Release(); Object.Destroy(target); Object.Destroy(image); }
        }
    }
}
