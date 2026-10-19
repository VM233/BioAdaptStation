using System.Collections;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] RectTransform grid;
        [SerializeField] RectTransform cellsRoot;
        [SerializeField] RectTransform piecesRoot;
        [SerializeField] PieceView piecePrefab;
        [SerializeField] OrganicGraphic selectionGraphic;
        [SerializeField] BoardEffects effects;
        [SerializeField] PassengerArtCatalog artwork;
        [SerializeField] Material spriteMaterial;
        [SerializeField, Range(.1f, 2)] float animationSpeed = 1;
        [SerializeField] Vector2 selectionSpans = new Vector2(1.98f, .94f);
        [SerializeField] Vector2 selectionVisualOffset = new Vector2(0, -.035f);
        readonly Dictionary<int, PieceView> pieces = new Dictionary<int, PieceView>();
        readonly List<PieceView> retiringPieces = new List<PieceView>();
        readonly List<SpriteGraphic> tiles = new List<SpriteGraphic>();
        SessionSnapshot snapshot;
        CellPosition selected;
        Direction direction;
        Vector2 selectionTarget;
        Vector2 selectionVelocity;
        Vector2 sizeVelocity;
        Vector2 selectionSize;
        float rejectTime;
        float localTime;
        bool paused;
        bool resolving;
        float CellSize => grid.rect.width / Mathf.Max(snapshot == null ? 6 : snapshot.Size, 1);
        public int VisiblePieceCount => pieces.Count;
        public RectTransform Grid => grid;
        public void ConfigureArtwork(PassengerArtCatalog catalog, Material material) { artwork = catalog; spriteMaterial = material; }
        public void Configure(RectTransform gridRect, RectTransform tilesRect, RectTransform organismsRect, PieceView prefab, OrganicGraphic cursor, BoardEffects reactionEffects)
        {
            grid = gridRect; cellsRoot = tilesRect; piecesRoot = organismsRect; piecePrefab = prefab;
            selectionGraphic = cursor; effects = reactionEffects;
        }
        public void SetPaused(bool value)
        {
            paused = value; effects.SetPaused(value);
            foreach (var view in pieces.Values) if (view != null) view.SetPaused(value);
            foreach (var view in retiringPieces) if (view != null) view.SetPaused(value);
        }
        public void Show(SessionSnapshot next, bool instant)
        {
            bool rebuild = snapshot == null || snapshot.LevelNumber != next.LevelNumber || snapshot.Size != next.Size || instant;
            snapshot = next;
            if (rebuild) Rebuild();
            var present = new HashSet<int>(); float step = CellSize;
            var separatedFamilies = new HashSet<int>();
            for (int row = 0; row < next.Size; row++) for (int col = 0; col < next.Size; col++)
            {
                var cell = new CellPosition(row, col); if (!next.IsActive(cell)) continue;
                var child = next.GetPiece(cell);
                if (child.Kind == PieceKind.Child && child.IsCrying) separatedFamilies.Add(child.FamilyId);
            }
            for (int row = 0; row < next.Size; row++) for (int col = 0; col < next.Size; col++)
            {
                var cell = new CellPosition(row, col); if (!next.IsActive(cell)) continue;
                var piece = next.GetPiece(cell); present.Add(piece.Id);
                var target = Position(cell); bool created = !pieces.TryGetValue(piece.Id, out var view);
                if (created) { view = Instantiate(piecePrefab, piecesRoot); view.name = "Organism " + piece.Id; pieces.Add(piece.Id, view); }
                view.Bind(piece, target, step, instant, next.ChildGraceSteps, separatedFamilies.Contains(piece.FamilyId)); view.SetPaused(paused);
                if (created && !instant) view.Enter(target + Vector2.up * step * 1.1f);
            }
            var retired = new List<int>();
            foreach (var entry in pieces)
            {
                if (present.Contains(entry.Key)) continue;
                if (entry.Value != null) { entry.Value.Retire(((RectTransform)entry.Value.transform).anchoredPosition + Vector2.down * step); retiringPieces.Add(entry.Value); }
                retired.Add(entry.Key);
            }
            foreach (int id in retired) pieces.Remove(id);
            SetSelection(selected, direction, resolving, instant);
        }
        void Rebuild()
        {
            foreach (var view in pieces.Values) if (view != null) { view.gameObject.SetActive(false); Destroy(view.gameObject); }
            foreach (var view in retiringPieces) if (view != null) { view.gameObject.SetActive(false); Destroy(view.gameObject); }
            retiringPieces.Clear();
            pieces.Clear();
            foreach (var tile in tiles) if (tile != null) { tile.gameObject.SetActive(false); Destroy(tile.gameObject); }
            tiles.Clear(); float step = CellSize;
            for (int row = 0; row < snapshot.Size; row++) for (int col = 0; col < snapshot.Size; col++)
            {
                var position = new CellPosition(row, col); if (!snapshot.IsActive(position)) continue;
                var go = new GameObject("Cell " + position, typeof(RectTransform), typeof(CanvasRenderer), typeof(SpriteGraphic)); go.transform.SetParent(cellsRoot, false);
                var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.anchoredPosition = Position(position); rect.sizeDelta = Vector2.one * step * .965f;
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(row * 37.2f + col * 19.4f) * .45f);
                var graphic = go.GetComponent<SpriteGraphic>(); graphic.material = spriteMaterial; graphic.raycastTarget = false;
                graphic.SetSprite(artwork.Cell); tiles.Add(graphic);
            }
        }
        public Vector2 Position(CellPosition position)
        {
            float step = CellSize; float extent = grid.rect.width;
            return new Vector2(-extent * .5f + (position.Column + .5f) * step, extent * .5f - (position.Row + .5f) * step);
        }
        public bool TryGetCell(Vector2 screenPosition, Camera eventCamera, out CellPosition position)
        {
            position = default;
            if (snapshot == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(grid, screenPosition, eventCamera, out var local)) return false;
            float half = grid.rect.width * .5f; float step = CellSize;
            int row = Mathf.FloorToInt((half - local.y) / step), col = Mathf.FloorToInt((local.x + half) / step);
            position = new CellPosition(row, col); return snapshot.IsActive(position);
        }
        public void SetSelection(CellPosition position, Direction nextDirection, bool busy, bool instant = false)
        {
            selected = position; direction = nextDirection; resolving = busy;
            if (snapshot == null) return;
            var neighbor = position.Neighbor(direction);
            selectionGraphic.gameObject.SetActive(snapshot.IsActive(position) && snapshot.IsActive(neighbor));
            selectionTarget = (Position(position) + Position(neighbor)) * .5f + selectionVisualOffset * CellSize;
            selectionSize = (direction == Direction.Right || direction == Direction.Left ? selectionSpans : new Vector2(selectionSpans.y, selectionSpans.x)) * CellSize;
            var rect = selectionGraphic.rectTransform;
            if (instant || rect.sizeDelta.x < 1)
            {
                rect.anchoredPosition = selectionTarget; rect.sizeDelta = selectionSize;
                selectionVelocity = sizeVelocity = Vector2.zero; PresentSelection();
            }
        }
        public void RejectSelection() { rejectTime = .4f; }
        public IEnumerator Play(ResolutionFrame frame)
        {
            if (frame.Kind == FrameKind.Wave)
            {
                effects.Wave(frame.Rows, frame.Columns, CellSize, frame.Snapshot.Size, frame.Chain); yield return Wait(.12f);
            }
            if (frame.Kind == FrameKind.SporeBurst)
            {
                foreach (var cell in frame.Affected) if (snapshot.GetPiece(cell).Kind == PieceKind.Spore) effects.Burst(Position(cell), CellSize, snapshot.GetPiece(cell).Id, true);
                yield return Wait(.12f);
            }
            var previous = snapshot;
            Show(frame.Snapshot, false);
            foreach (var cell in frame.Affected)
            {
                var piece = frame.Snapshot.GetPiece(cell);
                if (pieces.TryGetValue(piece.Id, out var view)) view.Punch(frame.Kind == FrameKind.Wave ? .3f : .15f);
                if (frame.Kind == FrameKind.Wave && piece.IsAdapted) effects.Burst(Position(cell), CellSize, piece.Id, false);
                if (frame.Kind == FrameKind.SporeBurst && previous.GetPiece(cell).Kind != PieceKind.Spore && piece.Kind == PieceKind.Spore) effects.Infection(Position(cell), CellSize, piece.Id);
            }
            float duration = frame.Kind == FrameKind.Wave ? .42f : frame.Kind == FrameKind.Influx ? .5f : frame.Kind == FrameKind.Squid ? .32f : frame.Kind == FrameKind.SporeBurst ? .38f : frame.Kind == FrameKind.Family ? .12f : frame.Kind == FrameKind.Settled ? .03f : .24f;
            yield return Wait(duration);
        }
        IEnumerator Wait(float seconds)
        {
            float elapsed = 0;
            while (elapsed < seconds) { if (!paused) elapsed += Time.unscaledDeltaTime * animationSpeed; yield return null; }
        }
        public void ClearEffects() { if (effects != null) effects.Clear(); rejectTime = 0; }
        public void ShowResult(SessionStatus status)
        {
            effects.Result(grid.rect.width, status == SessionStatus.Won);
        }
        void Update()
        {
            if (paused || snapshot == null || selectionGraphic == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); localTime += dt; rejectTime = Mathf.MoveTowards(rejectTime, 0, dt);
            retiringPieces.RemoveAll(view => view == null);
            var rect = (RectTransform)selectionGraphic.transform;
            rect.anchoredPosition = Vector2.SmoothDamp(rect.anchoredPosition, selectionTarget, ref selectionVelocity, .075f, float.PositiveInfinity, dt);
            rect.sizeDelta = Vector2.SmoothDamp(rect.sizeDelta, selectionSize, ref sizeVelocity, .07f, float.PositiveInfinity, dt);
            PresentSelection();
        }
        void PresentSelection()
        {
            var rect = selectionGraphic.rectTransform;
            rect.localRotation = Quaternion.Euler(0, 0, rejectTime > 0 ? Mathf.Sin(rejectTime * 85) * rejectTime * 9 : 0);
            selectionGraphic.SetData(new Vector4(2, 1, rect.sizeDelta.x / Mathf.Max(rect.sizeDelta.y, 1), 0), new Vector4(resolving ? .2f : .65f + Mathf.Sin(localTime * 3) * .15f, rejectTime * 2, 0, localTime));
        }
        void OnDestroy() { pieces.Clear(); retiringPieces.Clear(); tiles.Clear(); }
    }
}
