using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheMole.Managers;

namespace TheMole.UI
{
    /// <summary>
    /// Esc pause menu (self-building canvas so scene wiring is just this component).
    /// Buttons: Resume, Restart Floor, Volume sliders, Fullscreen, Main Menu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public bool IsPaused { get; private set; }

        // Kenney UI pack sprites (Resources/UI) — null-safe fallback to flat colours.
        // Silver buttons are recoloured dark yellow with white labels.
        private static readonly Color DarkYellow = new Color(0.78f, 0.62f, 0.18f);
        private static Sprite ButtonSprite => Resources.Load<Sprite>("UI/ui_button_grey");
        private static Sprite SliderBgSprite => Resources.Load<Sprite>("UI/ui_slider_bg");
        private static Sprite SliderHandleSprite => Resources.Load<Sprite>("UI/ui_slider_handle");

        private CanvasGroup _group;
        private GameObject _canvasRoot;

        private void Awake()
        {
            BuildUi();
            SetVisible(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();
        }

        public void TogglePause()
        {
            // Game-over/complete menus own timeScale while open — Esc must not resume behind them.
            if (GameManager.Instance != null && GameManager.Instance.IsEndStateOpen) return;
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            SetVisible(true);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
            {
                _group.alpha = visible ? 1f : 0f;
                _group.interactable = visible;
                _group.blocksRaycasts = visible;
            }
        }

        private void BuildUi()
        {
            _canvasRoot = new GameObject("PauseCanvas");
            _canvasRoot.transform.SetParent(transform, false);
            var canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            _canvasRoot.AddComponent<CanvasScaler>();
            _canvasRoot.AddComponent<GraphicRaycaster>();
            _group = _canvasRoot.AddComponent<CanvasGroup>();

            var dim = MakePanel(_canvasRoot.transform, new Color(0f, 0f, 0f, 0.72f), Vector2.zero, new Vector2(1920, 1080));
            dim.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            dim.GetComponent<RectTransform>().anchorMax = Vector2.one;
            dim.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            dim.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            MakeLabel(_canvasRoot.transform, "PAUSED", 64, new Vector2(0, 250));
            MakeButton(_canvasRoot.transform, "Resume", new Vector2(0, 140), Resume);
            MakeButton(_canvasRoot.transform, "Restart Floor", new Vector2(0, 55), () =>
            {
                Time.timeScale = 1f;
                AlarmManager.Instance?.ResetAlarm();
                TrustManager.Instance?.ResetTrust();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
            MakeButton(_canvasRoot.transform, "Main Menu", new Vector2(0, -30), () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MenuBuilding");
            });
            MakeButton(_canvasRoot.transform, "Fullscreen: " + (Screen.fullScreen ? "On" : "Off"), new Vector2(0, -115), () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
            });

            MakeSlider(_canvasRoot.transform, "Music", new Vector2(0, -205), 0f, () => AudioManager.Instance != null ? AudioManager.Instance.getMusicVolume() : 1f,
                v => AudioManager.Instance?.changeMusicVolume(v));
            MakeSlider(_canvasRoot.transform, "SFX", new Vector2(0, -265), 0f, () => AudioManager.Instance != null ? AudioManager.Instance.getSFXVolume() : 1f,
                v => AudioManager.Instance?.changeSFXVolume(v));
        }

        private GameObject MakePanel(Transform parent, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Panel");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private void MakeLabel(Transform parent, string text, int fontSize, Vector2 pos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = text;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(600, 80);
        }

        private void MakeButton(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button_" + text);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            ApplyButtonSkin(img);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(360, 52);

            var labelGo = new GameObject("Text");
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 30;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = text;
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        }

        private void MakeSlider(Transform parent, string labelText, Vector2 pos, float delay, System.Func<float> getValue, UnityEngine.Events.UnityAction<float> onChange)
        {
            MakeLabel(parent, labelText, 22, pos + new Vector2(-220, 0));
            var go = new GameObject("Slider_" + labelText);
            go.transform.SetParent(parent, false);
            if (go.GetComponent<RectTransform>() == null) go.AddComponent<RectTransform>();
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(280, 32);

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(go.transform, false);
            var bg = bgGo.AddComponent<Image>();
            ApplySliderBgSkin(bg);
            bg.color = new Color(1f, 1f, 1f, 0.35f);
            var brt = bgGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(go.transform, false);
            var fill = fillGo.AddComponent<Image>();
            fill.color = new Color(0.9f, 0.75f, 0.25f);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(go.transform, false);
            var handleImg = handleGo.AddComponent<Image>();
            if (SliderHandleSprite != null) handleImg.sprite = SliderHandleSprite;
            handleImg.color = Color.white;
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(24, 24);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = hrt;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(getValue());
            slider.onValueChanged.AddListener(onChange);
        }

        private static void ApplyButtonSkin(Image img)
        {
            if (ButtonSprite != null)
            {
                img.sprite = ButtonSprite;
                img.type = Image.Type.Sliced;
                img.color = DarkYellow;
            }
            else
            {
                img.color = new Color(0.55f, 0.42f, 0.12f, 0.95f); // flat dark-yellow fallback
            }
        }

        private static void ApplySliderBgSkin(Image img)
        {
            if (SliderBgSprite != null)
            {
                img.sprite = SliderBgSprite;
                img.type = Image.Type.Sliced;
            }
        }
    }
}
