using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class BoardAmbientMotion : MonoBehaviour
    {
        [SerializeField] GameController game;
        RectTransform rect;
        Vector2 origin;
        Vector3 baseScale;
        Quaternion baseRotation;
        float elapsed;
        public void Configure(GameController controller) { game = controller; }
        void OnEnable()
        {
            rect = (RectTransform)transform; origin = rect.anchoredPosition; baseScale = rect.localScale; baseRotation = rect.localRotation;
        }
        void OnDisable()
        {
            if (rect == null) return;
            rect.anchoredPosition = origin; rect.localScale = baseScale; rect.localRotation = baseRotation;
        }
        void Update()
        {
            if (!Application.isPlaying || rect == null || game == null || game.IsPaused) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            rect.anchoredPosition = origin + new Vector2(Mathf.Sin(elapsed * .63f) * 1.6f, Mathf.Sin(elapsed * .87f) * 3.2f);
            rect.localScale = Vector3.Scale(baseScale, new Vector3(1 + Mathf.Sin(elapsed * .87f) * .003f, 1 - Mathf.Sin(elapsed * .87f) * .003f, 1));
            rect.localRotation = baseRotation * Quaternion.Euler(0, 0, Mathf.Sin(elapsed * .56f) * .16f);
        }
    }
}
