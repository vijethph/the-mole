using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FalseAlarm.UI
{
    public class CompleteFloorMenu : MonoBehaviour
    {
        [SerializeField] CanvasGroup canvasGroup;
        private bool _isLoadingScene;

        // Start is called before the first frame update
        void Start()
        {
            EnsureCanvasGroup();
        }

        public void FloorChange()
        {
            if (_isLoadingScene)
                return;

            _isLoadingScene = true;

            Time.timeScale = 1f;
            DisableActiveSceneEventSystems();

            if (SceneManager.sceneCountInBuildSettings > 0)
            {
                if (SceneManager.GetActiveScene().buildIndex + 1 >= SceneManager.sceneCountInBuildSettings)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex, LoadSceneMode.Single);
                    return;
                }

                else
                {
                    SceneManager.LoadScene(0, LoadSceneMode.Single);
                    return;
                }
            }

            _isLoadingScene = false;
            Debug.LogError("[CompleteFloorMenu] Unable to load main menu scene. Check Build Settings and scene name.");
        }

        // Update is called once per frame
        public void ReturnMainMenu()
        {
            if (_isLoadingScene)
                return;

            _isLoadingScene = true;

            Time.timeScale = 1f;
            DisableActiveSceneEventSystems();

            if (SceneManager.sceneCountInBuildSettings > 0)
            {
                SceneManager.LoadScene(0, LoadSceneMode.Single);
                return;
            }

            _isLoadingScene = false;
            Debug.LogError("[CompleteFloorMenu] Unable to load main menu scene. Check Build Settings and scene name.");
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

            if (!isActiveAndEnabled)
                return;

            StartCoroutine(Open());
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
                canvasGroup.alpha += Time.deltaTime * 5f;
                yield return null;
            }

            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }
}

