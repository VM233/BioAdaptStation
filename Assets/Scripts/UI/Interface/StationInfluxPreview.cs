using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationInfluxPreview : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] PassengerArtCatalog artwork;
        [SerializeField] GameObject surface;
        [SerializeField] Text countdown;
        [SerializeField] Image[] bodies;
        [SerializeField] Image[] heads;
        public int VisiblePassengerCount { get; private set; }

        public void Configure(GameController controller, PassengerArtCatalog catalog, GameObject panel, Text counter, Image[] bodyLayers, Image[] headLayers)
        {
            game = controller; artwork = catalog; surface = panel; countdown = counter; bodies = bodyLayers; heads = headLayers;
        }

        void OnEnable() { if (Application.isPlaying) { game.SnapshotChanged += Show; Show(game.Snapshot); } }
        void OnDisable() { if (game != null) game.SnapshotChanged -= Show; }

        void Show(SessionSnapshot snapshot)
        {
            if (snapshot == null) return;
            surface.SetActive(snapshot.HasInflux); VisiblePassengerCount = 0;
            if (!snapshot.HasInflux) return;
            countdown.text = "↓  " + snapshot.StepsToInflux;
            for (int row = 0; row < 5; row++) for (int col = 0; col < 8; col++)
            {
                int index = row * 8 + col;
                var piece = row < snapshot.WaitingRows.Count && col < snapshot.WaitingRows[row].Count ? snapshot.WaitingRows[row][col] : default;
                bool visible = piece.Id != 0;
                bodies[index].transform.parent.gameObject.SetActive(visible);
                if (!visible) continue;
                VisiblePassengerCount++;
                var entry = artwork.Resolve(piece); bodies[index].sprite = entry.Body; heads[index].sprite = entry.Head;
                heads[index].gameObject.SetActive(entry.Head != null);
                var tint = new Color(1, 1, 1, 1 - row * .12f); bodies[index].color = tint; heads[index].color = tint;
            }
        }
    }
}
