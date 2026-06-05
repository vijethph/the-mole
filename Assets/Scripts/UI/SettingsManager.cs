using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TheMole.UI
{
    public class SettingsManager : MonoBehaviour
    {
        CanvasGroup canvasGroup;
        MainMenuUIManager mainMenuUIManager;

        [SerializeField] Slider musicSlider;

        [SerializeField] Slider sfxSlider;

        public void Start()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            mainMenuUIManager = FindAnyObjectByType<MainMenuUIManager>();
            musicSlider.value = AudioManager.Instance.getMusicVolume();
            sfxSlider.value = AudioManager.Instance.getSFXVolume();
        }


        public void sfxVolumeChange(float volume)
        {
            Debug.Log(volume);
            AudioManager.Instance.changeSFXVolume(volume);
        }

        public void musicVolumeChange(float volume)
        {
            AudioManager.Instance.changeMusicVolume(volume);

        }

        public void openSetting()
        {
            StartCoroutine(Open());
        }
        public void CloseSetting()
        {
            AudioManager.Instance.playSFX("ActivateButton");
            StartCoroutine(Close());
            if (mainMenuUIManager)
            {
                mainMenuUIManager.OpenMenu();
            }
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