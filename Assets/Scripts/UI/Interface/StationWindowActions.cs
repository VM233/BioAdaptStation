using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public enum StationWindowCommand { Close, Continue, Restart, Home, NewGame, ResumeGame, Quit }

    public sealed class StationWindowActions : MonoBehaviour
    {
        [SerializeField] Button[] buttons;
        [SerializeField] StationWindowCommand[] commands;
        UnityAction[] handlers;
        public event Action<StationWindowCommand> Requested;

        public void Configure(Button[] targets, StationWindowCommand[] actions) { buttons = targets; commands = actions; }

        void OnEnable()
        {
            if (!Application.isPlaying || buttons == null) return;
            handlers = new UnityAction[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var command = commands[i];
                handlers[i] = () => Requested?.Invoke(command);
                buttons[i].onClick.AddListener(handlers[i]);
            }
        }

        void OnDisable()
        {
            if (handlers == null) return;
            for (int i = 0; i < handlers.Length; i++) if (buttons[i] != null) buttons[i].onClick.RemoveListener(handlers[i]);
            handlers = null;
        }
    }
}
