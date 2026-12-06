using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationTypography : MonoBehaviour
    {
        [SerializeField] Font font;
        public Font Font => font;
        public void Configure(Font typeface) { font = typeface; Apply(); }
        void Awake() { if (Application.isPlaying) Apply(); }
        void Apply()
        {
            if (font == null) return;
            foreach (var label in GetComponentsInChildren<Text>(true))
            {
                label.font = font; label.fontStyle = FontStyle.Normal;
            }
        }
    }
}
