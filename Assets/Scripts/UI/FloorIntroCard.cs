using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TheMole.UI
{
    /// <summary>
    /// Full-screen floor intro card shown briefly on floor load
    /// ("Floor 2 — ACCOUNTS" + one flavor line), then fades out.
    /// Self-building canvas; non-interactive.
    /// </summary>
    public class FloorIntroCard : MonoBehaviour
    {
        [SerializeField] private string floorTitle = "Floor 1 — LOBBY";
        [SerializeField] private string floorFlavor = "Open the safe. Reach the exit. Trust no camera.";
        [SerializeField] private float holdSeconds = 2.2f;

        private void Start()
        {
            var root = new GameObject("IntroCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            root.AddComponent<CanvasScaler>();
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var dim = new GameObject("Dim");
            dim.transform.SetParent(root.transform, false);
            var dimImg = dim.AddComponent<Image>();
            dimImg.color = new Color(0.02f, 0.02f, 0.05f, 0.88f);
            var drt = dim.GetComponent<RectTransform>();
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
            drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;

            MakeText(root.transform, floorTitle, 52, new Vector2(0, 70), Color.white);
            MakeText(root.transform, floorFlavor, 24, new Vector2(0, -10), new Color(0.8f, 0.85f, 0.9f));

            StartCoroutine(FadeOut(group));
        }

        private IEnumerator FadeOut(CanvasGroup group)
        {
            yield return new WaitForSecondsRealtime(holdSeconds);
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - (t / 0.6f);
                yield return null;
            }
            group.alpha = 0f;
            Destroy(gameObject);
        }

        private void MakeText(Transform parent, string text, int fontSize, Vector2 pos, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = text;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1100, 90);
        }
    }
}
