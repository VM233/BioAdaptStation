using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class HomePromptPulse : MonoBehaviour
    {
        [SerializeField] Graphic label;
        [SerializeField, Range(0, 1)] float minimumAlpha = .22f;
        [SerializeField, Min(.1f)] float period = 1.35f;
        Color restingColor = Color.white;
        float elapsed;

        public void Configure(Graphic target) { label = target; restingColor = label.color; }
        void OnEnable()
        {
            if (label == null) return;
            restingColor = label.color; elapsed = 0; Present();
        }
        void OnDisable() { if (label != null) label.color = restingColor; }
        void Update() { elapsed += Time.unscaledDeltaTime; Present(); }
        void Present()
        {
            if (label == null) return;
            float brightness = .5f + Mathf.Cos(elapsed * Mathf.PI * 2 / period) * .5f;
            var color = restingColor; color.a *= Mathf.Lerp(minimumAlpha, 1, brightness); label.color = color;
        }
    }
}
