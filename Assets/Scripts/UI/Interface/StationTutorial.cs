using System;
using System.Collections.Generic;
using BioAdaptStation.Content;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationTutorial : MonoBehaviour
    {
        static readonly TutorialTopic[] ReadingOrder = { TutorialTopic.Movement, TutorialTopic.Exchange, TutorialTopic.Adaptation,
            TutorialTopic.Mission, TutorialTopic.Squid, TutorialTopic.Family, TutorialTopic.Spore, TutorialTopic.Influx };
        [SerializeField] Image illustration;
        [SerializeField] Sprite[] pages;
        [SerializeField] Button next;
        [SerializeField] Button previous;
        TutorialTopic[] visibleTopics;
        int sequenceIndex;
        float entered;
        public int PageIndex { get; private set; }
        public int PageCount => visibleTopics == null ? ReadingOrder.Length : visibleTopics.Length;
        public TutorialTopic CurrentTopic => (TutorialTopic)PageIndex;
        public event Action Completed;

        public void Configure(Image picture, Sprite[] artwork, Button forward, Button backward)
        {
            illustration = picture; pages = artwork; next = forward; previous = backward;
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            next.onClick.AddListener(NextPage); previous.onClick.AddListener(PreviousPage);
            entered = Time.unscaledTime;
            if (visibleTopics == null) ShowFirstPage(); else Present();
        }
        void OnDisable()
        {
            if (next != null) next.onClick.RemoveListener(NextPage);
            if (previous != null) previous.onClick.RemoveListener(PreviousPage);
        }
        public void ShowFirstPage() { ShowTopics(ReadingOrder); }
        public void ShowTopics(IReadOnlyList<TutorialTopic> topics)
        {
            if (topics == null || topics.Count == 0) throw new ArgumentException("A tutorial requires a topic.", nameof(topics));
            visibleTopics = new TutorialTopic[topics.Count];
            for (int i = 0; i < topics.Count; i++)
            {
                if (!Enum.IsDefined(typeof(TutorialTopic), topics[i])) throw new ArgumentOutOfRangeException(nameof(topics));
                visibleTopics[i] = topics[i];
            }
            sequenceIndex = 0; Present();
        }
        public void NextPage()
        {
            if (sequenceIndex == PageCount - 1) Completed?.Invoke();
            else { sequenceIndex++; Present(); }
            StationScreenFlow.ClearSelection();
        }
        public void PreviousPage() { sequenceIndex = Mathf.Max(0, sequenceIndex - 1); Present(); StationScreenFlow.ClearSelection(); }
        void Present()
        {
            PageIndex = (int)(visibleTopics == null ? TutorialTopic.Movement : visibleTopics[sequenceIndex]);
            illustration.sprite = pages[PageIndex];
            previous.gameObject.SetActive(sequenceIndex > 0);
            entered = Time.unscaledTime;
        }
        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || Time.unscaledTime - entered < .2f) return;
            if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) NextPage();
            else if (keys.leftArrowKey.wasPressedThisFrame) PreviousPage();
        }
    }
}
