using System;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationScreenFlow : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject home;
        [SerializeField] GameObject settings;
        [SerializeField] GameObject tutorial;
        [SerializeField] GameObject pauseMenu;
        [SerializeField] StationTutorial tutorialView;
        [SerializeField] StationPauseGraphic pauseGraphic;
        [SerializeField] Button startButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button tutorialButton;
        [SerializeField] Button pauseButton;
        [SerializeField] Button restartButton;
        [SerializeField] StationWindowActions[] windows;
        bool manualPause;
        bool ownsPause;
        bool previousPause;
        public event Action RunStarted;

        public bool IsHomeVisible => home != null && home.activeSelf;
        public bool IsSettingsVisible => settings != null && settings.activeSelf;
        public bool IsTutorialVisible => tutorial != null && tutorial.activeSelf;
        public bool IsPauseVisible => pauseMenu != null && pauseMenu.activeSelf;

        public void Configure(GameController controller, GameObject homeScreen, GameObject settingsScreen, GameObject tutorialScreen, GameObject pausedScreen,
            StationTutorial tutorialPresenter, StationPauseGraphic pauseIcon, Button start, Button options, Button help, Button pause, Button restart,
            StationWindowActions[] windowActions = null)
        {
            game = controller; home = homeScreen; settings = settingsScreen; tutorial = tutorialScreen; pauseMenu = pausedScreen;
            tutorialView = tutorialPresenter; pauseGraphic = pauseIcon; startButton = start; settingsButton = options;
            tutorialButton = help; pauseButton = pause; restartButton = restart;
            windows = windowActions;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            home.transform.parent.gameObject.SetActive(true);
            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(OpenSettings);
            tutorialButton.onClick.AddListener(OpenTutorial);
            pauseButton.onClick.AddListener(TogglePause);
            restartButton.onClick.AddListener(Restart);
            if (windows != null) foreach (var window in windows) window.Requested += OnWindowCommand;
            RefreshPause();
        }

        void OnDisable()
        {
            if (!Application.isPlaying) return;
            startButton.onClick.RemoveListener(StartGame);
            settingsButton.onClick.RemoveListener(OpenSettings);
            tutorialButton.onClick.RemoveListener(OpenTutorial);
            pauseButton.onClick.RemoveListener(TogglePause);
            restartButton.onClick.RemoveListener(Restart);
            if (windows != null) foreach (var window in windows) window.Requested -= OnWindowCommand;
            if (ownsPause && game != null) game.SetPaused(previousPause);
            ownsPause = false;
            home.transform.parent.gameObject.SetActive(false);
        }

        public void StartGame()
        {
            CloseWindows();
            home.SetActive(false);
            manualPause = false;
            RefreshPause();
            RunStarted?.Invoke();
            game.StartLevel(1);
            ClearSelection();
        }

        void OnWindowCommand(StationWindowCommand command)
        {
            switch (command)
            {
                case StationWindowCommand.Close: CloseModal(); break;
                case StationWindowCommand.Continue: TogglePause(); break;
                case StationWindowCommand.Restart: Restart(); break;
                case StationWindowCommand.Home: ShowHome(); break;
            }
        }

        public void ShowHome()
        {
            CloseWindows();
            manualPause = false;
            home.SetActive(true);
            RefreshPause();
            ClearSelection();
        }

        public void OpenSettings()
        {
            tutorial.SetActive(false);
            pauseMenu.SetActive(false);
            settings.SetActive(true);
            RefreshPause();
            ClearSelection();
        }

        public void OpenTutorial()
        {
            OpenTutorial(null);
        }

        public void OpenTutorial(IReadOnlyList<TutorialTopic> topics)
        {
            settings.SetActive(false);
            pauseMenu.SetActive(false);
            if (topics == null) tutorialView.ShowFirstPage(); else tutorialView.ShowTopics(topics);
            tutorial.SetActive(true);
            RefreshPause();
            ClearSelection();
        }

        public void CloseModal()
        {
            settings.SetActive(false);
            tutorial.SetActive(false);
            pauseMenu.SetActive(manualPause && !IsHomeVisible);
            RefreshPause();
            ClearSelection();
        }

        public void TogglePause()
        {
            if (IsHomeVisible) return;
            CloseWindows();
            if (game.IsPaused)
            {
                manualPause = false;
                ownsPause = false;
                game.SetPaused(false);
            }
            else manualPause = true;
            pauseMenu.SetActive(manualPause);
            RefreshPause();
            ClearSelection();
        }

        public void Restart()
        {
            if (IsHomeVisible) return;
            CloseWindows();
            manualPause = false;
            RefreshPause();
            game.RestartLevel();
            ClearSelection();
        }

        void CloseWindows()
        {
            settings.SetActive(false);
            tutorial.SetActive(false);
            pauseMenu.SetActive(false);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsSettingsVisible || IsTutorialVisible) CloseModal();
                else if (!IsHomeVisible) TogglePause();
            }
            else if (IsHomeVisible && !IsSettingsVisible && !IsTutorialVisible && keyboard.anyKey.wasPressedThisFrame) StartGame();
        }

        void LateUpdate()
        {
            RefreshPause();
            if (pauseGraphic != null) pauseGraphic.SetPaused(game.IsPaused);
        }

        void RefreshPause()
        {
            bool requested = IsHomeVisible || IsSettingsVisible || IsTutorialVisible || manualPause;
            if (requested && !ownsPause) { previousPause = game.IsPaused; ownsPause = true; }
            if (requested)
            {
                if (!game.IsPaused) game.SetPaused(true);
            }
            else if (ownsPause)
            {
                ownsPause = false;
                game.SetPaused(previousPause);
            }
        }

        public static void ClearSelection()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
