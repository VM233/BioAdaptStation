using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationHud : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] Image battery;
        [SerializeField] Text moves;
        [SerializeField] Text remainingPercentage;
        float target;
        public void Configure(GameController controller, Image meter, Text counter, Text percentage = null)
        {
            game = controller; battery = meter; moves = counter; remainingPercentage = percentage;
        }
        void OnEnable() { if (Application.isPlaying) { game.SnapshotChanged += Show; Show(game.Snapshot); } }
        void OnDisable() { if (game != null) game.SnapshotChanged -= Show; }
        void Show(SessionSnapshot snapshot)
        {
            if (snapshot == null) return;
            target = Mathf.Clamp01(1 - snapshot.AdaptationRate);
            moves.text = snapshot.HasMoveLimit ? $"行动步数：{snapshot.Moves}/{snapshot.MoveLimit}" : $"行动步数：{snapshot.Moves}";
            moves.color = snapshot.HasMoveLimit && snapshot.MovesRemaining <= 2 ? new Color(1, .38f, .24f) : new Color(.72f, 1, .3f);
            if (remainingPercentage != null) remainingPercentage.text = Mathf.RoundToInt(target * 100) + "%";
        }
        void Update() { if (!game.IsPaused) battery.fillAmount = Mathf.MoveTowards(battery.fillAmount, target, Time.unscaledDeltaTime * 1.5f); }
    }
}
