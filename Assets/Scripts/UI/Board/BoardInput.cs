using BioAdaptStation.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace BioAdaptStation.Runtime
{
    public sealed class BoardInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] GameController game;
        [SerializeField] bool keyboardInputEnabled = true;
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] bool developmentShortcuts = true;
        #endif
        CellPosition pressed;
        bool hasPress;
        bool dragged;
        int pointerId;
        int pressedRevision;
        int pressedMoves;
        InputActionMap keyboard;
        public bool KeyboardInputEnabled { get => keyboardInputEnabled; set => keyboardInputEnabled = value; }
        public void Configure(GameController controller) { game = controller; }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (keyboard == null)
            {
                keyboard = new InputActionMap("BioAdaptBoard");
                Bind("Up", "w", () => game.MoveSelection(-1, 0), "upArrow");
                Bind("Down", "s", () => game.MoveSelection(1, 0), "downArrow");
                Bind("Left", "a", () => game.MoveSelection(0, -1), "leftArrow");
                Bind("Right", "d", () => game.MoveSelection(0, 1), "rightArrow");
                Bind("Rotate", "space", () => game.RotateSelection());
                Bind("Swap", "enter", () => game.ConfirmSwap(), "numpadEnter");
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
                Bind("Restart", "r", () => { if (developmentShortcuts) game.RestartLevel(); });
                Bind("NextDebug", "rightBracket", () => { if (developmentShortcuts && game.Snapshot != null) game.StartLevel(Mathf.Min(game.LevelCount, game.Snapshot.LevelNumber + 1)); });
                Bind("PreviousDebug", "leftBracket", () => { if (developmentShortcuts && game.Snapshot != null) game.StartLevel(Mathf.Max(1, game.Snapshot.LevelNumber - 1)); });
            #endif
            }
            keyboard.Enable();
        }
        void Bind(string name, string key, System.Action action, string alternative = null)
        {
            var input = keyboard.AddAction(name, InputActionType.Button, "<Keyboard>/" + key);
            if (alternative != null) input.AddBinding("<Keyboard>/" + alternative);
            input.performed += _ => { if (CanReceiveKeyboard()) action(); };
        }
        bool CanReceiveKeyboard()
        {
            if (!keyboardInputEnabled || game == null || game.IsPaused || game.IsInputSuppressed || !game.isActiveAndEnabled) return false;
            var selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            return selected == null || selected.GetComponent<Selectable>() == null;
        }
        void OnDisable() { hasPress = false; keyboard?.Disable(); }
        void OnDestroy() { keyboard?.Dispose(); }
        public void OnPointerDown(PointerEventData data)
        {
            if (hasPress && game != null && (pressedRevision != game.SessionRevision || game.IsBusy)) hasPress = false;
            if (game == null || game.IsPaused || game.IsInputSuppressed || hasPress) return;
            if (data.button == PointerEventData.InputButton.Right) { game.RotateSelection(); return; }
            if (data.button != PointerEventData.InputButton.Left || !game.BoardView.TryGetCell(data.position, data.pressEventCamera, out pressed)) return;
            int version = game.SessionRevision; game.InspectPiece(pressed);
            if (version != game.SessionRevision) return;
            game.SetSelection(pressed);
            if (version != game.SessionRevision || game.IsBusy) return;
            pointerId = data.pointerId; pressedRevision = version; pressedMoves = game.Snapshot.Moves; hasPress = true; dragged = false;
        }
        public void OnDrag(PointerEventData data)
        {
            if (!hasPress || data.pointerId != pointerId) return;
            if (pressedRevision != game.SessionRevision || game.IsBusy || game.IsPaused || game.IsInputSuppressed || pressedMoves != game.Snapshot.Moves) { hasPress = false; return; }
            if (game.BoardView.TryGetCell(data.position, data.pressEventCamera, out var cell) && cell != pressed) dragged = true;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (!hasPress || data.pointerId != pointerId) return;
            hasPress = false;
            if (pressedRevision != game.SessionRevision || game.IsBusy || game.IsPaused || game.IsInputSuppressed || pressedMoves != game.Snapshot.Moves) return;
            if (!game.BoardView.TryGetCell(data.position, data.pressEventCamera, out var cell)) return;
            if (dragged && pressed.Distance(cell) == 1) game.TrySwap(pressed, cell);
            else if (!dragged && data.clickCount >= 2) game.ConfirmSwap();
        }
    }
}
