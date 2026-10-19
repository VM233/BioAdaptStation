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
        [SerializeField] StationHomeMenu homeMenu;
        [SerializeField] StationIllustrationSequence introduction;
        [SerializeField] StationIllustrationSequence ending;
        [SerializeField] CampaignProgress progress;
        bool manualPause;
        bool ownsPause;
        bool previousPause;
        public event Action RunStarted;

        public bool IsHomeVisible => home != null && home.activeSelf;
        public bool IsSettingsVisible => settings != null && settings.activeSelf;
        public bool IsTutorialVisible => tutorial != null && tutorial.activeSelf;
        public bool IsPauseVisible => pauseMenu != null && pauseMenu.activeSelf;
        public bool IsCinematicVisible => (introduction != null && introduction.gameObject.activeSelf) || (ending != null && ending.gameObject.activeSelf);

        public void Configure(GameController controller, GameObject homeScreen, GameObject settingsScreen, GameObject tutorialScreen, GameObject pausedScreen,
            StationTutorial tutorialPresenter, StationPauseGraphic pauseIcon, Button start, Button options, Button help, Button pause, Button restart,
            StationWindowActions[] windowActions = null, StationHomeMenu menu = null,
            StationIllustrationSequence opening = null, StationIllustrationSequence finale = null, CampaignProgress campaign = null)
        {
            game = controller; home = homeScreen; settings = settingsScreen; tutorial = tutorialScreen; pauseMenu = pausedScreen;
            tutorialView = tutorialPresenter; pauseGraphic = pauseIcon; startButton = start; settingsButton = options;
            tutorialButton = help; pauseButton = pause; restartButton = restart;
            windows = windowActions;
            homeMenu = menu; introduction = opening; ending = finale; progress = campaign;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            home.transform.parent.gameObject.SetActive(true);
            startButton.onClick.AddListener(RevealHomeMenu);
            settingsButton.onClick.AddListener(OpenSettings);
            tutorialButton.onClick.AddListener(OpenTutorial);
            pauseButton.onClick.AddListener(TogglePause);
            restartButton.onClick.AddListener(Restart);
            if (windows != null) foreach (var window in windows) window.Requested += OnWindowCommand;
            tutorialView.Completed += CloseModal;
            if (introduction != null) introduction.Completed += BeginFirstLevel;
            if (ending != null) ending.Completed += ShowHome;
            if (homeMenu != null) homeMenu.Show(progress != null && progress.CanResume);
            RefreshPause();
        }

        void OnDisable()
        {
            if (!Application.isPlaying) return;
            startButton.onClick.RemoveListener(RevealHomeMenu);
            settingsButton.onClick.RemoveListener(OpenSettings);
            tutorialButton.onClick.RemoveListener(OpenTutorial);
            pauseButton.onClick.RemoveListener(TogglePause);
            restartButton.onClick.RemoveListener(Restart);
            if (windows != null) foreach (var window in windows) window.Requested -= OnWindowCommand;
            tutorialView.Completed -= CloseModal;
            if (introduction != null) introduction.Completed -= BeginFirstLevel;
            if (ending != null) ending.Completed -= ShowHome;
            if (ownsPause && game != null) game.SetPaused(previousPause);
            ownsPause = false;
            home.transform.parent.gameObject.SetActive(false);
        }

        public void StartGame() { StartGame(true); }
        public void StartGame(bool playIntroduction)
        {
            CloseWindows();
            home.SetActive(false);
            ResetRunPause();
            progress?.Clear();
            RunStarted?.Invoke();
            if (ending != null) ending.Hide();
            if (playIntroduction && introduction != null) introduction.Play(); else BeginFirstLevel();
            RefreshPause();
            ClearSelection();
        }

        void ResetRunPause()
        {
            manualPause = ownsPause = previousPause = false;
            game.SetPaused(false);
        }

        void RevealHomeMenu() { if (homeMenu != null) homeMenu.Reveal(); else StartGame(); }
        void BeginFirstLevel()
        {
            if (introduction != null) introduction.Hide();
            game.StartLevel(1); progress?.Begin(); RefreshPause(); game.SuppressInputForCurrentFrame(); ClearSelection();
        }
        public void ResumeGame()
        {
            if (progress == null || !progress.CanResume) return;
            CloseWindows(); home.SetActive(false); ResetRunPause();
            if (!progress.Resume()) { ShowHome(); return; }
            RefreshPause(); game.SuppressInputForCurrentFrame(); ClearSelection();
            if (game.Snapshot.Status == BioAdaptStation.Domain.SessionStatus.Won && game.Snapshot.LevelNumber == game.LevelCount) ShowEnding();
        }
        public void ShowEnding()
        {
            if (ending == null || game.IsBusy || game.Snapshot == null || game.Snapshot.Status != BioAdaptStation.Domain.SessionStatus.Won || game.Snapshot.LevelNumber != game.LevelCount) return;
            CloseWindows(); home.SetActive(false); manualPause = false;
            progress?.Clear(); ending.Play(); RefreshPause(); ClearSelection();
        }
        void Quit()
        {
            progress?.Save(); Application.Quit();
        }

        void OnWindowCommand(StationWindowCommand command)
        {
            switch (command)
            {
                case StationWindowCommand.Close: CloseModal(); break;
                case StationWindowCommand.Continue: TogglePause(); break;
                case StationWindowCommand.Restart: Restart(); break;
                case StationWindowCommand.Home: ShowHome(); break;
                case StationWindowCommand.NewGame: StartGame(); break;
                case StationWindowCommand.ResumeGame: ResumeGame(); break;
                case StationWindowCommand.Quit: Quit(); break;
            }
        }

        public void ShowHome()
        {
            CloseWindows();
            manualPause = false;
            if (introduction != null) introduction.Hide();
            if (ending != null) ending.Hide();
            home.SetActive(true);
            if (homeMenu != null) homeMenu.Show(progress != null && progress.CanResume, true);
            progress?.Save();
            RefreshPause();
            ClearSelection();
        }

        public void OpenSettings()
        {
            if (IsCinematicVisible) return;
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
            if (IsCinematicVisible) return;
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
            game.SuppressInputForCurrentFrame();
            ClearSelection();
        }

        public void TogglePause()
        {
            if (IsHomeVisible || IsCinematicVisible) return;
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
            game.SuppressInputForCurrentFrame();
            ClearSelection();
        }

        public void Restart()
        {
            if (IsHomeVisible || IsCinematicVisible) return;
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
            if (keyboard == null || game.IsInputSuppressed || IsCinematicVisible) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsSettingsVisible || IsTutorialVisible) CloseModal();
                else if (!IsHomeVisible) TogglePause();
            }
            else if (IsHomeVisible && !IsSettingsVisible && !IsTutorialVisible && keyboard.anyKey.wasPressedThisFrame)
            {
                if (homeMenu == null || !homeMenu.IsMenuVisible) RevealHomeMenu();
                else if (keyboard.enterKey.wasPressedThisFrame)
                {
                    if (progress != null && progress.CanResume) ResumeGame(); else StartGame();
                }
            }
        }

        void LateUpdate()
        {
            RefreshPause();
            if (pauseGraphic != null) pauseGraphic.SetPaused(game.IsPaused);
        }

        void RefreshPause()
        {
            bool requested = IsHomeVisible || IsSettingsVisible || IsTutorialVisible || IsCinematicVisible || manualPause;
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
