using UnityEngine;
using UnityEngine.UI;
using TheMole.Managers;

namespace TheMole.Miscellaneous
{
    /// <summary>
    /// Alarm moment feedback: pulsing red vignette overlay while an alarm is
    /// active, plus music ducking through AudioManager.
    /// </summary>
    public class AlarmFeedback : MonoBehaviour
    {
        private Image _vignette;
        private bool _alarmActive;

        private void Start()
        {
            var root = new GameObject("AlarmVignetteCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 70;
            root.AddComponent<CanvasScaler>();
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var go = new GameObject("Vignette");
            go.transform.SetParent(root.transform, false);
            _vignette = go.AddComponent<Image>();
            _vignette.color = new Color(0.75f, 0.05f, 0.05f, 0f);
            var rt = _vignette.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            if (AlarmManager.Instance != null)
            {
                AlarmManager.Instance.OnAlarmChanged += OnAlarmChanged;
                OnAlarmChanged(AlarmManager.Instance.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (AlarmManager.Instance != null)
                AlarmManager.Instance.OnAlarmChanged -= OnAlarmChanged;
            AudioManager.Instance?.SetMusicDuck(false);
        }

        private void OnAlarmChanged(AlarmManager.AlarmState state)
        {
            _alarmActive = state == AlarmManager.AlarmState.Active;
            AudioManager.Instance?.SetMusicDuck(_alarmActive);
            if (!_alarmActive && _vignette != null)
            {
                var c = _vignette.color;
                c.a = 0f;
                _vignette.color = c;
            }
        }

        private void Update()
        {
            if (!_alarmActive || _vignette == null) return;
            float pulse = 0.16f + 0.10f * Mathf.Sin(Time.unscaledTime * 6f);
            var c = _vignette.color;
            c.a = pulse;
            _vignette.color = c;
        }
    }
}
