using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TheMole.Player;

namespace TheMole.UI
{
    /// <summary>
    /// Floor 1 silent tutorial: one contextual hint at a time at the bottom of
    /// the screen, each dismissed by using the action (or after a timeout).
    /// </summary>
    public class TutorialHints : MonoBehaviour
    {
        private Text _label;
        private ThiefController _thief;
        private Vector3 _thiefStartPos;
        private bool _thiefStartCaptured;

        private void Start()
        {
            var root = new GameObject("HintCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            root.AddComponent<CanvasScaler>();
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var go = new GameObject("HintText");
            go.transform.SetParent(root.transform, false);
            _label = go.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 26;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = Color.white;
            var rt = _label.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 90);
            rt.sizeDelta = new Vector2(1200, 60);

            _thief = FindAnyObjectByType<ThiefController>();
            StartCoroutine(RunHints());
        }

        private IEnumerator RunHints()
        {
            yield return ShowUntil("WASD — move the Thief.  SHIFT — sprint.", () =>
                _thief != null && Vector3.Distance(_thief.transform.position, _thiefStartPos) > 2f, 20f);
            yield return ShowUntil("TAB — switch between Thief and the Mole (admin).\nMole actions cost TRUST. At zero trust, the Mole is caught.", () =>
                Input.GetKey(KeyCode.Tab), 9f);
            yield return ShowUntil("E — interact (doors, safe).  SPACE — knockout a lone guard in a dark partition.", () =>
                Input.GetKey(KeyCode.E), 9f);
            yield return ShowUntil("Stay out of guard and camera cones. False alarms pull guards away.", null, 7f);
            _label.text = string.Empty;
            Destroy(gameObject);
        }

        private IEnumerator ShowUntil(string text, System.Func<bool> doneCondition, float maxSeconds)
        {
            if (_thief != null && !_thiefStartCaptured)
            {
                _thiefStartPos = _thief.transform.position;
                _thiefStartCaptured = true;
            }
            _label.text = text;
            float elapsed = 0f;
            while (elapsed < maxSeconds)
            {
                elapsed += Time.deltaTime;
                if (doneCondition != null && doneCondition()) break;
                yield return null;
            }
            _label.text = string.Empty;
        }
    }
}
