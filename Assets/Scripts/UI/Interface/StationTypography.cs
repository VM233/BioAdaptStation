using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationTypography : MonoBehaviour
    {
        static Font font;
        void Awake()
        {
            if (!Application.isPlaying) return;
            if (font == null)
            {
                var installed = Font.GetOSInstalledFontNames();
                var names = new[] { "LeeFont蒙黑体", "Microsoft YaHei", "Microsoft YaHei UI", "Noto Sans CJK SC", "Arial" };
                font = Font.CreateDynamicFontFromOSFont(names.FirstOrDefault(name => installed.Contains(name)) ?? "Arial", 48);
            }
            foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;
        }
    }
}
