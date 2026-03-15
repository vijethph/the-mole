using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FalseAlarm.UI
{
    public class GameOverMenu : MonoBehaviour
    {
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] private string mainMenuSceneName = "MenuBuilding";
        private bool _isLoadingScene;
        private Coroutine _openCoroutine;

        // Start is called before the first frame update
        void Start()
        {
            EnsureCanvasGroup();
        }

        // Update is called once per frame
        public void ReturnMainMenu()
        {
            if (_isLoadingScene)
                return;
            AudioManager.Instance.playSFX("ActivateButton");

            _isLoadingScene = true;

            Time.timeScale = 1f;
            DisableActiveSceneEventSystems();

            if (!string.IsNullOrWhiteSpace(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
                return;
            }

            if (SceneManager.sceneCountInBuildSettings > 0)
            {
                SceneManager.LoadScene(0, LoadSceneMode.Single);
                return;
            }

            _isLoadingScene = false;
            Debug.LogError("[GameOverMenu] Unable to load main menu scene. Check Build Settings and scene name.");
        }

        private static void DisableActiveSceneEventSystems()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);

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

        public void OpenMenu()
        {
            if (!this)
                return;

            if (!gameObject.activeInHierarchy)
                gameObject.SetActive(true);

            EnsureCanvasGroup();

            if (canvasGroup is null)
                return;

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            if (!isActiveAndEnabled)
                return;

            if (_openCoroutine is not null)
                StopCoroutine(_openCoroutine);

            _openCoroutine = StartCoroutine(Open());
        }

        private void EnsureCanvasGroup()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        private IEnumerator Open()
        {
            if (!this)
                yield break;

            if (canvasGroup == null)
                yield break;

            while (canvasGroup.alpha < 1)
            {
                canvasGroup.alpha += Time.unscaledDeltaTime * 5f;
                yield return null;
            }

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            _openCoroutine = null;
        }
    }
}
