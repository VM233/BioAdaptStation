using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class StationOnboarding : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] StationScreenFlow screens;
        [SerializeField] TutorialGuideCatalog guides;
        [SerializeField] bool automaticallyShow = true;
        readonly HashSet<int> presentedLevels = new HashSet<int>();
        int pendingLevel = -1;
        int pendingRevision = -1;

        public bool AutomaticallyShow
        {
            get => automaticallyShow;
            set { automaticallyShow = value; if (!value) pendingLevel = pendingRevision = -1; }
        }
        public void Configure(GameController controller, StationScreenFlow flow, TutorialGuideCatalog catalog)
        {
            game = controller; screens = flow; guides = catalog;
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            game.SnapshotChanged += Observe; screens.RunStarted += BeginRun; Observe(game.Snapshot);
        }
        void OnDisable()
        {
            if (game != null) game.SnapshotChanged -= Observe;
            if (screens != null) screens.RunStarted -= BeginRun;
        }
        void BeginRun() { presentedLevels.Clear(); pendingLevel = pendingRevision = -1; }
        void Observe(SessionSnapshot snapshot)
        {
            if (!automaticallyShow || snapshot == null || !ReferenceEquals(snapshot, game.Snapshot) || snapshot.Status != SessionStatus.Playing || snapshot.Moves != 0) return;
            if (presentedLevels.Contains(snapshot.LevelNumber) || guides.GetTopics(snapshot.LevelNumber).Count == 0) return;
            pendingLevel = snapshot.LevelNumber; pendingRevision = game.SessionRevision; TryPresent();
        }
        void LateUpdate() { TryPresent(); }
        void TryPresent()
        {
            if (!automaticallyShow || pendingLevel < 0 || game.Snapshot == null) return;
            if (game.SessionRevision != pendingRevision || game.Snapshot.LevelNumber != pendingLevel || game.Snapshot.Moves != 0)
            {
                pendingLevel = pendingRevision = -1; return;
            }
            if (screens.IsHomeVisible || screens.IsSettingsVisible || screens.IsTutorialVisible || screens.IsPauseVisible || screens.IsCinematicVisible || game.IsPaused || game.IsBusy) return;
            int level = pendingLevel; pendingLevel = pendingRevision = -1; presentedLevels.Add(level);
            screens.OpenTutorial(guides.GetTopics(level));
        }
    }
}
