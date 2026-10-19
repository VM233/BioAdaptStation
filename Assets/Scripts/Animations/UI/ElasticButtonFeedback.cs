using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class ElasticButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField] RectTransform visual;
        Selectable selectable;
        Vector3 restingScale;
        Vector2 restingPosition;
        Vector2 size = Vector2.one;
        Vector2 velocity;
        float depth;
        float depthVelocity;
        float releaseTime;
        int pointer;
        bool hover;
        bool pressed;
        bool initialized;
        public RectTransform Visual => visual;

        public void Configure(RectTransform target) { visual = target; }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (visual == null) return;
            selectable = GetComponent<Selectable>(); restingScale = visual.localScale; restingPosition = visual.anchoredPosition;
            initialized = true; ResetState();
        }
        void OnDisable()
        {
            if (!initialized || visual == null) return;
            ResetState(); visual.localScale = restingScale; visual.anchoredPosition = restingPosition;
        }
        bool CanPress => initialized && selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable();
        public void OnPointerEnter(PointerEventData data) { if (CanPress) hover = true; }
        public void OnPointerExit(PointerEventData data) { hover = false; pressed = false; releaseTime = 0; }
        public void OnPointerDown(PointerEventData data)
        {
            if (!CanPress || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId; Press();
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (!pressed || data.pointerId != pointer || data.button != PointerEventData.InputButton.Left) return;
            Release();
        }
        public void OnSubmit(BaseEventData data)
        {
            if (!CanPress) return;
            Press(); releaseTime = Time.unscaledTime + .085f;
        }
        void Press()
        {
            pressed = true; releaseTime = 0; size = new Vector2(.94f, .76f); velocity = Vector2.zero;
            depth = 7; depthVelocity = 0; Present();
        }
        void Release() { pressed = false; releaseTime = 0; velocity += new Vector2(2.5f, 4.5f); depthVelocity -= 45; }
        void ResetState()
        {
            hover = pressed = false; releaseTime = 0; size = Vector2.one; velocity = Vector2.zero; depth = depthVelocity = 0;
        }
        void Update()
        {
            if (!initialized) return;
            if (!CanPress) { hover = pressed = false; releaseTime = 0; }
            if (releaseTime > 0 && Time.unscaledTime >= releaseTime) Release();
            float dt = Mathf.Min(Time.unscaledDeltaTime, .025f);
            var target = pressed ? new Vector2(.94f, .76f) : Vector2.one * (hover ? 1.07f : 1);
            velocity += ((target - size) * 270 - velocity * 15) * dt;
            size += velocity * dt;
            depthVelocity += (((pressed ? 7 : 0) - depth) * 270 - depthVelocity * 15) * dt;
            depth += depthVelocity * dt; Present();
        }
        void Present()
        {
            visual.localScale = Vector3.Scale(restingScale, new Vector3(size.x, size.y, 1));
            visual.anchoredPosition = restingPosition + Vector2.down * depth;
        }
    }
}
