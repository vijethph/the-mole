using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FalseAlarm.UI
{
    public class MainMenuUIManager : MonoBehaviour
    {

        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] SettingsManager settingsGroup;

        // Start is called before the first frame update
        void Start()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            settingsGroup = FindAnyObjectByType<SettingsManager>();
        }

        // Update is called once per frame
        void Update()
        {

        }

        public void StartGame()
        {
            AudioManager.Instance.playSFX("ActivateButton");
            int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (SceneManager.sceneCountInBuildSettings > nextSceneIndex)
            {
                SceneManager.LoadScene(nextSceneIndex);
            }
        }

        public void OpenSettings()
        {
            AudioManager.Instance.playSFX("ActivateButton");
            if (settingsGroup is null)
            {
                Debug.LogError("No Settings Manaager in scene");
                return;
            }

            settingsGroup.openSetting();
            CloseMenu();
        }

        public void QuitGame()
        {
            Application.Quit();
        }

        public void OpenMenu()
        {
            StartCoroutine(Open());
        }
        public void CloseMenu()
        {
            StartCoroutine(Close());
        }
        private IEnumerator Open()
        {
            while (canvasGroup.alpha < 1)
            {
                canvasGroup.alpha += Time.deltaTime * 4f;
                yield return null;
            }

            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private IEnumerator Close()
        {
            while (canvasGroup.alpha > 0)
            {
                canvasGroup.alpha -= Time.deltaTime * 4f;
                yield return null;
            }

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

}
