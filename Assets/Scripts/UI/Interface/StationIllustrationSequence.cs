using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationIllustrationSequence : MonoBehaviour
    {
        [SerializeField] Image illustration;
        [SerializeField] Image outgoing;
        [SerializeField] Sprite[] pages;
        [SerializeField] Button next;
        [SerializeField] Button previous;
        [SerializeField] bool timedPlayback;
        const float SkipUnlockSeconds = 1.5f;
        const float AutoAdvanceSeconds = 3;
        float entered;
        float transition;
        bool completing;
        public int PageIndex { get; private set; }
        public event Action Completed;

        public void Configure(Image picture, Image fadingPicture, Sprite[] frames, Button forward, Button backward, bool timed = false)
        {
            illustration = picture; outgoing = fadingPicture; pages = frames; next = forward; previous = backward;
            timedPlayback = timed; PresentButtons();
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            next.onClick.AddListener(Advance);
            previous.onClick.AddListener(Back);
        }
        void OnDisable()
        {
            if (next != null) next.onClick.RemoveListener(Advance);
            if (previous != null) previous.onClick.RemoveListener(Back);
        }
        public void Play()
        {
            PageIndex = 0; completing = false; transition = 1;
            illustration.sprite = pages[0]; outgoing.color = Color.clear;
            entered = Time.unscaledTime;
            gameObject.SetActive(true); PresentButtons();
        }
        public void Hide() { gameObject.SetActive(false); }
        public void Advance()
        {
            if (!isActiveAndEnabled || completing || Time.unscaledTime - entered < (timedPlayback ? SkipUnlockSeconds : .35f)) return;
            StationScreenFlow.ClearSelection();
            if (PageIndex == pages.Length - 1) { completing = true; Completed?.Invoke(); }
            else Show(PageIndex + 1);
        }
        public void Back()
        {
            if (timedPlayback || !isActiveAndEnabled || PageIndex == 0 || completing || Time.unscaledTime - entered < .35f) return;
            Show(PageIndex - 1); StationScreenFlow.ClearSelection();
        }
        void Show(int index)
        {
            outgoing.sprite = illustration.sprite; outgoing.color = Color.white;
            PageIndex = index; illustration.sprite = pages[index]; transition = 0; entered = Time.unscaledTime;
            PresentButtons();
        }
        void PresentButtons()
        {
            next.gameObject.SetActive(!timedPlayback);
            previous.gameObject.SetActive(!timedPlayback && PageIndex > 0);
        }
        void Update()
        {
            transition = Mathf.Min(1, transition + Time.unscaledDeltaTime * 4);
            outgoing.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, transition));
            illustration.color = Color.white;
            var keys = Keyboard.current;
            if (timedPlayback)
            {
                if (Time.unscaledTime - entered >= AutoAdvanceSeconds || keys != null && keys.anyKey.wasPressedThisFrame) Advance();
                return;
            }
            if (keys == null) return;
            if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) Advance();
            else if (keys.leftArrowKey.wasPressedThisFrame) Back();
        }
    }
}
