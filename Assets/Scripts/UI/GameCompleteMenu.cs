using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FalseAlarm.UI
{
    public class GameCompleteMenu : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MenuBuilding";
        [SerializeField] private string firstFloorSceneName = "Floor1";
        private bool _isLoadingScene;

        public void ReturnMainMenu()
        {
            if (_isLoadingScene)
                return;
            _isLoadingScene = true;
            AudioManager.Instance.playSFX("ActivateButton");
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
            Debug.LogError("[GameCompleteMenu] Unable to load main menu scene. Check Build Settings and scene name.");
        }

        public void PlayAgain()
        {
            if (_isLoadingScene)
                return;
            AudioManager.Instance.playSFX("ActivateButton");

            _isLoadingScene = true;
            Time.timeScale = 1f;
            DisableActiveSceneEventSystems();

            if (!string.IsNullOrWhiteSpace(firstFloorSceneName) && Application.CanStreamedLevelBeLoaded(firstFloorSceneName))
            {
                SceneManager.LoadScene(firstFloorSceneName, LoadSceneMode.Single);
                return;
            }

            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1, LoadSceneMode.Single);
                return;
            }

            _isLoadingScene = false;
            Debug.LogError("[GameCompleteMenu] Unable to load first floor scene. Check Build Settings and scene name.");
        }

        public void QuitGame()
        {
            Application.Quit();
        }

        private static void DisableActiveSceneEventSystems()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);

            foreach (EventSystem system in systems)
            {
                if (system is null)
                    continue;

                if (system.gameObject.scene != activeScene)
                    continue;

                system.enabled = false;
                if (system.gameObject.activeSelf)
                    system.gameObject.SetActive(false);
            }
        }
    }
}
