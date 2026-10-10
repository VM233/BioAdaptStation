using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class PieceView : MonoBehaviour
    {
        [SerializeField] OrganicGraphic body;
        [SerializeField] OrganicGraphic actionPips;
        [SerializeField] OrganicGraphic familyMark;
        [SerializeField] OrganicGraphic horizontalMark;
        [SerializeField] OrganicGraphic verticalMark;
        RectTransform rect;
        Vector2 target;
        Vector2 motionPosition;
        Vector2 velocity;
        float wobble;
        float wobbleVelocity;
        float scale = 1;
        float scaleVelocity;
        float rotation;
        float rotationVelocity;
        float elapsed;
        float pulse;
        float infectionFlash;
        bool paused;
        bool retiring;
        PieceSnapshot piece;
        public int PieceId => piece.Id;
        public bool IsRetiring => retiring;
        public bool IsSettled => Vector2.Distance(motionPosition, target) < .4f && Mathf.Abs(wobble) < .006f;
        public void Configure(OrganicGraphic graphic, OrganicGraphic timer, OrganicGraphic family, OrganicGraphic horizontal, OrganicGraphic vertical)
        {
            body = graphic; actionPips = timer; familyMark = family; horizontalMark = horizontal; verticalMark = vertical;
        }
        void Awake() { rect = (RectTransform)transform; }
        public void Bind(PieceSnapshot snapshot, Vector2 position, float cellSize, bool instant, int childGraceSteps)
        {
            if (rect == null) rect = (RectTransform)transform;
            bool changed = piece.Id != snapshot.Id || piece.IsAdapted != snapshot.IsAdapted || piece.Kind != snapshot.Kind;
            bool infected = piece.Id == snapshot.Id && piece.Kind != PieceKind.Spore && snapshot.Kind == PieceKind.Spore;
            if (instant || snapshot.Kind != PieceKind.Spore) infectionFlash = 0;
            else if (infected) infectionFlash = 1;
            piece = snapshot; target = position; rect.sizeDelta = Vector2.one * cellSize * .92f;
            if (instant) { motionPosition = position; rect.anchoredPosition = position; velocity = Vector2.zero; }
            else if (changed) Punch(.24f);
            bool timed = snapshot.Kind == PieceKind.Squid || snapshot.Kind == PieceKind.Spore;
            int totalPips = snapshot.IsCrying ? childGraceSteps + 1 : snapshot.Timer;
            int filledPips = snapshot.IsCrying ? snapshot.AwaySteps : snapshot.Timer;
            actionPips.gameObject.SetActive(timed || snapshot.IsCrying);
            actionPips.SetData(new Vector4(8, totalPips, 3, 0), new Vector4(filledPips, snapshot.IsCrying ? 1 : 0, 0, 0));
            familyMark.gameObject.SetActive(snapshot.Kind == PieceKind.Parent || snapshot.Kind == PieceKind.Child);
            familyMark.SetData(new Vector4(9, snapshot.FamilyId, 22f / 18, 0), Vector4.zero);
            horizontalMark.gameObject.SetActive(snapshot.Kind == PieceKind.Spore);
            verticalMark.gameObject.SetActive(snapshot.Kind == PieceKind.Spore);
            horizontalMark.color = snapshot.Horizontal ? new Color(1, 1, 1, .95f) : new Color(.4f, .4f, .4f, .8f);
            verticalMark.color = snapshot.Vertical ? new Color(1, 1, 1, .95f) : new Color(.4f, .4f, .4f, .8f);
            UpdateGraphic();
            retiring = false;
        }
        public void Enter(Vector2 origin) { motionPosition = origin; rect.anchoredPosition = origin; scale = .15f; scaleVelocity = 0; Punch(.2f); }
        public void Retire(Vector2 destination) { target = destination; retiring = true; }
        public void SetPaused(bool value) { paused = value; }
        public void Punch(float strength) { wobbleVelocity += strength * 24; scaleVelocity += strength * 6; pulse = 1; }
        void Update()
        {
            if (paused || rect == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .033f); elapsed += dt;
            motionPosition = Vector2.SmoothDamp(motionPosition, target, ref velocity, .105f, float.PositiveInfinity, dt);
            Spring(ref wobble, ref wobbleVelocity, 0, 170, 11, dt);
            Spring(ref scale, ref scaleVelocity, retiring ? 0 : 1, 160, 16, dt);
            float speedTilt = Mathf.Clamp(velocity.x * -.009f, -13, 13);
            Spring(ref rotation, ref rotationVelocity, speedTilt, 90, 13, dt);
            float phase = elapsed * 1.7f + piece.Id * 1.73f;
            float breathe = Mathf.Sin(phase) * .04f;
            float drift = retiring ? 0 : rect.sizeDelta.x * .014f;
            rect.anchoredPosition = motionPosition + new Vector2(Mathf.Sin(phase * .64f), Mathf.Cos(phase * .81f)) * drift;
            float cry = piece.IsCrying ? Mathf.Sin(elapsed * 28) * 2 : 0;
            rect.localScale = new Vector3(scale * (1 + wobble + breathe), scale * (1 - wobble - breathe), 1);
            rect.localRotation = Quaternion.Euler(0, 0, rotation + Mathf.Sin(phase * .73f) * 3.5f + cry);
            pulse = Mathf.MoveTowards(pulse, 0, dt * 2.5f);
            infectionFlash = Mathf.MoveTowards(infectionFlash, 0, dt * 1.3f);
            UpdateGraphic();
            if (retiring && scale < .025f) Destroy(gameObject);
        }
        void UpdateGraphic()
        {
            body.SetData(new Vector4((int)piece.Appearance, piece.Id * .37f, piece.FamilyId, infectionFlash), new Vector4(piece.IsAdapted ? 1 : 0, piece.IsCrying ? 1 : 0, pulse, elapsed));
        }
        static void Spring(ref float value, ref float speed, float targetValue, float stiffness, float damping, float dt)
        {
            speed += ((targetValue - value) * stiffness - speed * damping) * dt; value += speed * dt;
        }
    }
}
