using Akim.Core;
using Akim.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Duraklatma butonu + paneli. Telefon arka plana gidince (arama, bildirim,
    /// uygulama degisimi) oyun KENDILIGINDEN durur; donuste oyuncu "DEVAM" der.
    /// </summary>
    public class PauseController : MonoBehaviour
    {
        public Button pauseButton;
        public CanvasGroup panel;
        public Button resumeButton;
        public Button restartButton;
        public Button menuButton;
        public string menuSceneName = "01_MainMenu";

        GameManager game;

        void Start()
        {
            game = Services.Get<GameManager>();
            if (pauseButton != null) pauseButton.onClick.AddListener(Pause);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (menuButton != null) menuButton.onClick.AddListener(Menu);
            SetPanel(false, true);
        }

        void Update()
        {
            // buton yalnizca oynarken gorunur (olum/zafer/secim panellerinde gizli)
            if (pauseButton == null) return;
            if (game == null) game = Services.Get<GameManager>();
            bool show = game != null && (game.State == GameState.Playing || game.State == GameState.Paused);
            if (pauseButton.gameObject.activeSelf != show) pauseButton.gameObject.SetActive(show);
        }

        // Sadece telefonda: editor/test calisirken odak olaylari oyunu durdurmasin.
        void OnApplicationPause(bool paused)
        {
            if (paused && Application.isMobilePlatform) Pause();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && Application.isMobilePlatform) Pause();
        }

        public void Pause()
        {
            if (game == null) game = Services.Get<GameManager>();
            if (game == null || game.State != GameState.Playing) return;
            game.SetPaused(true);
            SetPanel(true, false);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
        }

        public void Resume()
        {
            if (game == null || game.State != GameState.Paused) return;
            SetPanel(false, false);
            game.SetPaused(false);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
        }

        void Restart()
        {
            game?.AbandonRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Menu()
        {
            game?.AbandonRun();
            Time.timeScale = 1f;
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
            SceneManager.LoadScene(menuSceneName);
        }

        void SetPanel(bool visible, bool instant)
        {
            if (panel == null) return;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
            if (instant || !visible)
            {
                panel.alpha = visible ? 1f : 0f;
                panel.gameObject.SetActive(visible);
                return;
            }
            panel.gameObject.SetActive(true);
            Tweener.FadeCanvas(panel, 0f, 1f, 0.15f);
            Tweener.PunchScale(panel.transform, 0.94f, 1f, 0.2f);
        }
    }
}
