using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(OrganicGraphic))]
    public sealed class BoardFrameMotion : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] OrganicGraphic frame;
        [SerializeField, Range(0, .03f)] float rippleAmplitude = .022f;
        [SerializeField, Min(.05f)] float rippleSpeed = 1;
        [SerializeField] float seed = 13;
        GameController subscribedGame;
        SessionSnapshot previous;
        int revision;
        float elapsed;
        float displacement;
        float velocity;

        public void Configure(GameController controller, OrganicGraphic graphic)
        {
            Unbind(); game = controller; frame = graphic;
            if (Application.isPlaying && isActiveAndEnabled) Bind();
        }
        void OnEnable()
        {
            if (Application.isPlaying) Bind();
        }
        void OnDisable()
        {
            Unbind(); displacement = 0; velocity = 0;
            if (Application.isPlaying) Present();
        }
        void Bind()
        {
            if (game == null || subscribedGame != null) return;
            subscribedGame = game; game.SnapshotChanged += OnSnapshotChanged;
            revision = game.SessionRevision; previous = game.Snapshot; Present();
        }
        void Unbind()
        {
            if (subscribedGame == null) return;
            subscribedGame.SnapshotChanged -= OnSnapshotChanged; subscribedGame = null;
        }
        void OnSnapshotChanged(SessionSnapshot snapshot)
        {
            if (game == null || !ReferenceEquals(snapshot, game.Snapshot)) return;
            if (revision != game.SessionRevision)
            {
                revision = game.SessionRevision; elapsed = 0; displacement = 0; velocity = 0;
            }
            else if (previous != null)
            {
                float impulse = snapshot.AdaptedCount > previous.AdaptedCount ? 6 : snapshot.ShiftCount > previous.ShiftCount ? 5 : snapshot.Moves > previous.Moves ? 3 : 0;
                velocity = Mathf.Clamp(velocity + impulse, -7, 7);
            }
            previous = snapshot; Present();
        }
        void Update()
        {
            if (!Application.isPlaying || game == null || !game.isActiveAndEnabled || game.IsPaused) return;
            float delta = Mathf.Min(Time.unscaledDeltaTime, .05f); elapsed += delta;
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta * 120)); float step = delta / steps;
            for (int i = 0; i < steps; i++)
            {
                velocity += (-120 * displacement - 10 * velocity) * step;
                displacement += velocity * step;
            }
            Present();
        }
        void Present()
        {
            if (frame == null) return;
            var rect = frame.rectTransform.rect;
            frame.SetData(new Vector4(0, seed, rect.width / Mathf.Max(rect.height, 1), 0), new Vector4(rippleAmplitude, displacement, 0, elapsed * rippleSpeed));
        }
    }
}
