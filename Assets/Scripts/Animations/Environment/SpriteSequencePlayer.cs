using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(Image))]
    public sealed class SpriteSequencePlayer : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] Image image;
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(.1f)] float framesPerSecond = 24;
        float elapsed;

        public int FrameIndex { get; private set; }
        public int FrameCount => frames == null ? 0 : frames.Length;
        public float FramesPerSecond => framesPerSecond;
        public void Bind(GameController controller) { game = controller; }

        public void Configure(GameController controller, Image target, Sprite[] sequence, float playbackRate = 24)
        {
            game = controller;
            image = target;
            frames = sequence;
            framesPerSecond = Mathf.Max(.1f, playbackRate);
            elapsed = 0;
            Present();
        }

        void OnEnable() { elapsed = 0; Present(); }

        void Update()
        {
            if (game != null && (!game.isActiveAndEnabled || game.IsPaused)) return;
            elapsed += Time.unscaledDeltaTime;
            Present();
        }

        void Present()
        {
            if (image == null || FrameCount == 0) return;
            FrameIndex = Mathf.FloorToInt(elapsed * framesPerSecond) % frames.Length;
            image.sprite = frames[FrameIndex];
        }
    }
}
