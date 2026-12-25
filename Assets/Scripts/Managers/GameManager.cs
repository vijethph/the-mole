using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheMole.Guards;
using TheMole.UI;

// Central coordinator for win/lose/restart flows.
// Singleton — one instance per floor scene. Other systems hook into this via Instance.
// Safe, Exit, guards, cameras, and TrustManager all call methods here.

namespace TheMole.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private bool _safeOpened;

        [SerializeField] private CompleteFloorMenu completeMenu;
        [SerializeField] private GameOverMenu gameOverMenu;
        [Header("Floor Progression")]
        [SerializeField] private List<string> floorSceneOrder = new() { "Floor1", "Floor2", "Floor3", "Floor4", "Floor5" };
        [SerializeField] private string gameCompleteSceneName = "GameComplete";
        private bool _isResolvingThiefCaught;
        private bool _isGameOverUiOpen;
        private bool _isActiveInstance;

        /// <summary>True while a game-over/complete end-state menu owns the screen (pause must not fight it).</summary>
        public bool IsEndStateOpen => _isGameOverUiOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _isActiveInstance = true;

            EnsureSingleEventSystem();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSingleEventSystem();
            ResolveUiMenus();
        }

        private void ResolveUiMenus()
        {
            if (completeMenu == null)
                completeMenu = FindSceneObjectIncludingInactive<CompleteFloorMenu>() ??
                               FindAnyObjectByType<CompleteFloorMenu>();

            if (gameOverMenu == null)
                gameOverMenu = FindSceneObjectIncludingInactive<GameOverMenu>() ??
                               FindAnyObjectByType<GameOverMenu>();
        }

        private static T FindSceneObjectIncludingInactive<T>() where T : Component
        {
            Scene activeScene = SceneManager.GetActiveScene();
            T[] candidates = Resources.FindObjectsOfTypeAll<T>();

            foreach (T candidate in candidates)
            {
                if (candidate is null)
                    continue;

                GameObject gameObject = candidate.gameObject;
                if (!gameObject.scene.IsValid() || gameObject.scene != activeScene)
                    continue;

                return candidate;
            }

            return null;
        }

        private void EnsureSingleEventSystem()
        {
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (systems.Length <= 1)
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            EventSystem keep = systems.FirstOrDefault(system => system.gameObject.scene == activeScene) ?? systems[0];

            foreach (EventSystem system in systems)
            {
                if (system == keep)
                    continue;

                Debug.LogWarning($"[GameManager] Destroying duplicate EventSystem on '{system.gameObject.name}'.");
                Destroy(system.gameObject);
            }
        }

        private static void DisableActiveSceneEventSystems()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);

            foreach (EventSystem system in systems)
            {
                if (system == null)
                    continue;

                if (system.gameObject.scene != activeScene)
                    continue;

                system.enabled = false;
                if (system.gameObject.activeSelf)
                    system.gameObject.SetActive(false);
            }
        }

        private static void DisableSceneGraphicRaycastersExcept(GameObject keepRoot)
        {
            if (keepRoot == null)
                return;

            GraphicRaycaster[] raycasters = FindObjectsByType<GraphicRaycaster>(FindObjectsSortMode.None);
            Transform keepTransform = keepRoot.transform;

            foreach (GraphicRaycaster raycaster in raycasters)
            {
                if (raycaster == null)
                    continue;

                bool isMenuRaycaster = raycaster.transform == keepTransform || raycaster.transform.IsChildOf(keepTransform);
                raycaster.enabled = isMenuRaycaster;
            }
        }

        private static void SetGameplayPaused(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
        }

        private bool IsGameplayFloorScene()
        {
            string activeSceneName = SceneManager.GetActiveScene().name;
            if (string.IsNullOrWhiteSpace(activeSceneName))
                return false;

            return floorSceneOrder is not null && floorSceneOrder.Any(
                sceneName => string.Equals(sceneName, activeSceneName, StringComparison.OrdinalIgnoreCase));
        }

        private void Start()
        {
            if (!_isActiveInstance || Instance != this)
                return;

            ResolveUiMenus();

            bool isGameplayScene = IsGameplayFloorScene();
            if (isGameplayScene && completeMenu == null)
            {
                Debug.LogWarning("[GameManager] CompleteFloorMenu is missing in a gameplay floor scene.");
            }

            if (isGameplayScene && gameOverMenu == null)
            {
                Debug.LogWarning("[GameManager] GameOverMenu is missing in a gameplay floor scene.");
            }

            if (AudioManager.Instance != null)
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
            SetGameplayPaused(false);

            if (TryLoadNextProgressionScene())
                return;

            ResolveUiMenus();
            if (completeMenu != null)
            {
                completeMenu.OpenMenu();
                return;
            }

            Debug.LogWarning("[GameManager] CompleteFloorMenu not found. Reloading current scene as fallback.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private bool TryLoadNextProgressionScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            string currentSceneName = activeScene.name;

            if (floorSceneOrder is null || floorSceneOrder.Count == 0)
            {
                Debug.LogWarning("[GameManager] floorSceneOrder is empty. Cannot resolve progression.");
                return false;
            }

            int currentFloorIndex = floorSceneOrder.FindIndex(
                sceneName => string.Equals(sceneName, currentSceneName, StringComparison.OrdinalIgnoreCase));

            if (currentFloorIndex < 0)
            {
                Debug.LogWarning($"[GameManager] Active scene '{currentSceneName}' is not in floorSceneOrder.");
                return false;
            }

            int nextFloorIndex = currentFloorIndex + 1;
            if (nextFloorIndex < floorSceneOrder.Count)
            {
                string nextFloorSceneName = floorSceneOrder[nextFloorIndex];
                if (!Application.CanStreamedLevelBeLoaded(nextFloorSceneName))
                {
                    Debug.LogWarning($"[GameManager] Next floor scene '{nextFloorSceneName}' is not loadable. Check Build Settings.");
                    return false;
                }

                Debug.Log($"[GameManager] Loading next floor: {nextFloorSceneName}.");
                SceneManager.LoadScene(nextFloorSceneName, LoadSceneMode.Single);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(gameCompleteSceneName) &&
                Application.CanStreamedLevelBeLoaded(gameCompleteSceneName))
            {
                Debug.Log($"[GameManager] Final floor cleared. Loading game complete scene '{gameCompleteSceneName}'.");
                SceneManager.LoadScene(gameCompleteSceneName, LoadSceneMode.Single);
                return true;
            }

            Debug.LogWarning("[GameManager] Final floor cleared but gameCompleteSceneName is not loadable. Falling back to CompleteFloorMenu.");
            return false;
        }

        /// <summary>Called when a guard or camera detects the Thief.</summary>
        public void OnThiefCaught()
        {
            Debug.Log("[GameManager] Thief caught! Restarting floor.");
            // Reset subsystems before scene reload so event subscribers clean up.
            AlarmManager.Instance?.ResetAlarm();
            TrustManager.Instance?.ResetTrust();
            _isResolvingThiefCaught = false;
            _isGameOverUiOpen = false;
            SetGameplayPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnThiefCaught(Vector2 thiefPosition)
        {
            if (_isResolvingThiefCaught)
                return;

            if (_isGameOverUiOpen)
                return;

            _isResolvingThiefCaught = true;
            AlarmManager.Instance?.ResetAlarm();

            bool initialEscapeAvailability = TryGetKnockoutEscapeAvailability(out int initialGuardCount);

            Debug.Log($"[GameManager] Catch resolution armed. EscapeAvailable={initialEscapeAvailability}, GuardCount={initialGuardCount}.");

            GuardAI[] guards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
            foreach (GuardAI guard in guards)
                guard.StartChasingThief(thiefPosition);

            StartCoroutine(ResolveThiefCaughtOutcome());
        }

        private static bool TryGetKnockoutEscapeAvailability(out int guardCount)
        {
            TheMole.Player.KnockoutController knockoutController =
                FindAnyObjectByType<TheMole.Player.KnockoutController>();

            guardCount = knockoutController?.CurrentPartition?.GuardCount ?? 0;
            return knockoutController?.CurrentPartition is not null && guardCount == 1;
        }

        private IEnumerator ResolveThiefCaughtOutcome()
        {
            // Use unscaled time so this sequence still resolves if gameplay is currently paused.
            yield return new WaitForSecondsRealtime(2f);

            bool canEscapeNow = TryGetKnockoutEscapeAvailability(out int guardCountNow);

            if (guardCountNow > 1)
            {
                Debug.Log($"[GameManager] Catch resolution: {guardCountNow} guards in partition — forcing game over.");
                OnThiefCaughtGameOver();
                yield break;
            }

            if (canEscapeNow)
            {
                TheMole.Player.ThiefController thief = FindAnyObjectByType<TheMole.Player.ThiefController>();
                if (thief != null)
                    thief.EnterKnockoutWindow();

                _isResolvingThiefCaught = false;
                yield break;
            }

            Debug.Log("[GameManager] Catch resolution: no single-guard knockout path available — game over.");

            OnThiefCaughtGameOver();
        }

        public void OnThiefCaughtGameOver()
        {
            if (_isGameOverUiOpen)
                return;

            Debug.Log("[GameManager] Thief cornered by multiple guards — GAME OVER.");
            AlarmManager.Instance?.ResetAlarm();
            TrustManager.Instance?.ResetTrust();
            _isResolvingThiefCaught = false;
            _isGameOverUiOpen = true;
            SetGameplayPaused(true);

            ResolveUiMenus();

            if (gameOverMenu != null)
            {
                if (!gameOverMenu.gameObject.activeInHierarchy)
                    gameOverMenu.gameObject.SetActive(true);

                DisableSceneGraphicRaycastersExcept(gameOverMenu.gameObject);
                gameOverMenu.OpenMenu();
                return;
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnThiefKnockoutRestart()
        {
            Debug.Log("[GameManager] Knockout successful during catch sequence — restarting floor.");
            _isGameOverUiOpen = false;
            SetGameplayPaused(false);
            OnThiefCaught();
        }

        /// <summary>Called when Trust reaches zero — instant game over.</summary>
        public void TriggerMoleRaid()
        {
            Debug.Log("[GameManager] Mole caught — GAME OVER.");
            _isGameOverUiOpen = false;
            SetGameplayPaused(false);
            DisableActiveSceneEventSystems();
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