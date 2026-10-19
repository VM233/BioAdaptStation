using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class ModalEntrance : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] CanvasGroup opacity;
        float elapsed;
        public void Configure(RectTransform content, CanvasGroup fade) { panel = content; opacity = fade; }
        void OnEnable() { elapsed = 0; if (Application.isPlaying) Present(); }
        void Update() { elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f); Present(); }
        void Present()
        {
            if (panel == null || opacity == null) return;
            float spring = 1 - Mathf.Exp(-elapsed * 10) * Mathf.Cos(elapsed * 15);
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(.86f, 1, spring);
            opacity.alpha = Mathf.Clamp01(elapsed * 7);
        }
    }
}
