using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Central coordinator for win/lose/restart flows.
// Singleton — one instance per floor scene. Other systems hook into this via Instance.
// Safe, Exit, guards, cameras, and TrustManager all call methods here.

namespace FalseAlarm.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private bool _safeOpened;

        private CompleteFloorMenu completeMenu;
        private GameOverMenu gameOverMenu;

        private void Awake()
        {
            if (Instance is null)
                Instance = this;
            else
                Destroy(gameObject);
        }
        private void Start()
        {
            Debug.Log(AudioManager.Instance);
            completeMenu= FindAnyObjectByType<CompleteFloorMenu>();
            gameOverMenu = FindAnyObjectByType<GameOverMenu>();
            if(completeMenu is null)
            {
                Debug.LogWarning("No Complete Floor Canvas, this could be a problem or intentional");
            }
            if(gameOverMenu is null)
            {
                Debug.LogWarning("No GameOver Canvas, this could be a problem or intentional");
            }
            if (AudioManager.Instance is not null)
            {
                AudioManager.Instance.playMusic("MainMusic");
            }
            else
            {
                Debug.LogWarning("[GameManager] AudioManager instance not found in this scene.");
            }
        }

        /// <summary>Called by Safe when the Thief successfully opens it.</summary>
        public void OnSafeOpened()
        {
            _safeOpened = true;
            Debug.Log("[GameManager] Safe opened! Find the exit.");
            // TODO: play safe-open SFX, show HUD indicator
        }

        /// <summary>Called by the Exit trigger when the Thief reaches it.</summary>
        public void OnExitReached()
        {
            if (!_safeOpened)
            {
                Debug.Log("[GameManager] Cannot exit — safe not yet opened.");
                return;
            }

            Debug.Log("[GameManager] Floor complete!");
            completeMenu.OpenMenu();
            // TODO: load next floor scene or show level-complete screen
        }

        /// <summary>Called when a guard or camera detects the Thief.</summary>
        public void OnThiefCaught()
        {
            Debug.Log("[GameManager] Thief caught! Restarting floor.");
            // Reset subsystems before scene reload so event subscribers clean up.
            AlarmManager.Instance?.ResetAlarm();
            TrustManager.Instance?.ResetTrust();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Called when Trust reaches zero — instant game over.</summary>
        public void TriggerMoleRaid()
        {
            Debug.Log("[GameManager] Mole caught — GAME OVER.");
            // TODO: show game-over screen
            SceneManager.LoadScene(0);
        }

        /// <summary>Called when a mole command targets a malfunctioning device.</summary>
        public void OnMalfunctionDetected(string deviceType)
        {
            Debug.Log($"[GameManager] Equipment malfunction: {deviceType}");
            // TODO: show ambiguous "Equipment malfunction" HUD toast
        }
    }
}