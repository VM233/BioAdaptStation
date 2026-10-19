using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class TemporaryResultPanel : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject surface;
        [SerializeField] RectTransform card;
        [SerializeField] CanvasGroup opacity;
        [SerializeField] ResultArtwork artwork;
        [SerializeField] Button actionButton;
        [SerializeField] StationScreenFlow screens;
        int displayedRevision = -1;
        float elapsed;
        public bool IsVisible => surface != null && surface.activeSelf;
        public Button ActionButton => actionButton;
        public void BindFlow(StationScreenFlow flow) { screens = flow; }

        public void Configure(GameController controller, GameObject panel, RectTransform resultCard, CanvasGroup fade, ResultArtwork art, Button button, StationScreenFlow flow = null)
        {
            Unsubscribe(); Hide(); game = controller; surface = panel; card = resultCard; opacity = fade;
            artwork = art; actionButton = button;
            screens = flow;
            Hide();
            if (Application.isPlaying && isActiveAndEnabled) { Subscribe(); Refresh(); }
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            Subscribe(); Refresh();
        }

        void OnDisable() { Unsubscribe(); Hide(); }

        void Subscribe()
        {
            if (game != null) { game.LevelEnded += OnResult; game.SnapshotChanged += OnResult; }
            if (actionButton != null) actionButton.onClick.AddListener(Act);
        }

        void Unsubscribe()
        {
            if (game != null) { game.LevelEnded -= OnResult; game.SnapshotChanged -= OnResult; }
            if (actionButton != null) actionButton.onClick.RemoveListener(Act);
        }

        void OnResult(SessionSnapshot snapshot) { Refresh(); }

        void Refresh()
        {
            if (game == null || !game.isActiveAndEnabled || surface == null || game.Snapshot == null || game.IsBusy || game.Snapshot.Status == SessionStatus.Playing) { Hide(); return; }
            if (IsVisible && displayedRevision == game.SessionRevision) return;
            bool won = game.Snapshot.Status == SessionStatus.Won;
            bool next = won && (game.Snapshot.LevelNumber < game.LevelCount || screens != null);
            displayedRevision = game.SessionRevision; elapsed = 0;
            opacity.alpha = 0; card.localScale = Vector3.one * .65f; actionButton.interactable = false;
            artwork.Show(won, next, game.Snapshot.Failure);
            surface.SetActive(true);
        }

        void Hide()
        {
            displayedRevision = -1;
            if (surface == null) return;
            surface.SetActive(false);
            var events = EventSystem.current; var selected = events == null ? null : events.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(surface.transform)) events.SetSelectedGameObject(null);
        }

        void Act()
        {
            if (!IsVisible || game == null || game.IsBusy || game.IsPaused || !actionButton.interactable) return;
            if (game.Snapshot.Status == SessionStatus.Won && game.Snapshot.LevelNumber < game.LevelCount) game.NextLevel();
            else if (game.Snapshot.Status == SessionStatus.Won && screens != null) screens.ShowEnding();
            else if (game.Snapshot.Status != SessionStatus.Playing) game.RestartLevel();
        }

        void LateUpdate()
        {
            Refresh();
            if (!IsVisible) return;
            actionButton.interactable = !game.IsPaused && elapsed >= .3f;
            if (game.IsPaused) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            float spring = 1 - Mathf.Exp(-elapsed * 9) * Mathf.Cos(elapsed * 17);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(.65f, 1, spring);
            card.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 17) * Mathf.Exp(-elapsed * 7) * 5);
            opacity.alpha = Mathf.Clamp01(elapsed * 5);
            artwork.Present(elapsed);
        }
    }
}
