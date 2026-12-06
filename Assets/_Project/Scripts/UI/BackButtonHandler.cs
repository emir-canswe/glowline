using Akim.Core;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// ANDROID GERİ TUŞU. Önceden hiçbir şey yapmıyordu.
    ///   Oyunda : oynarken -> duraklat, duraklatılmışken -> devam.
    ///   Menüde : alt panelde -> ana ekrana dön, ana ekranda -> uygulamadan çık.
    /// Yeni Input System'de Android geri tuşu Escape olarak gelir.
    /// </summary>
    public class BackButtonHandler : MonoBehaviour
    {
        public PauseController pause;
        public MainMenuController menu;

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
#else
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
#endif
            if (pause != null)
            {
                var game = Services.Get<GameManager>();
                if (game == null) return;
                if (game.State == GameState.Playing) pause.Pause();
                else if (game.State == GameState.Paused) pause.Resume();
                return;
            }

            if (menu != null)
            {
                if (!menu.GoBack()) Application.Quit();
            }
        }
    }
}
