using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using TheMole.Managers;

namespace TheMole.UI
{
    /// <summary>
    /// Updates a TextMeshPro label to show the current trust value each frame.
    /// </summary>
    public class TrustDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private UnityEngine.UI.Image trustBar;

        private static readonly Color TrustGood = new Color(0.25f, 0.85f, 0.35f);
        private static readonly Color TrustMid = new Color(0.95f, 0.75f, 0.2f);
        private static readonly Color TrustBad = new Color(0.9f, 0.2f, 0.2f);

        private void Awake()
        {
            if (label is null)
                label = GetComponent<TMP_Text>();
            if (trustBar is null)
            {
                // Prefer the child explicitly named "Fill" so a background image
                // sibling doesn't get mistaken for the fill bar.
                var fill = transform.Find("Fill");
                trustBar = (fill != null ? fill.GetComponent<UnityEngine.UI.Image>() : null)
                    ?? GetComponentInChildren<UnityEngine.UI.Image>();
            }
            if (trustBar is not null)
                trustBar.type = UnityEngine.UI.Image.Type.Filled; // fillAmount is a no-op otherwise
        }

        private void Update()
        {
            if (TrustManager.Instance is null) return;
            if (label is not null)
                label.text = $"Trust: {TrustManager.Instance.CurrentTrust}";
            if (trustBar is not null)
            {
                float frac = Mathf.Clamp01(TrustManager.Instance.CurrentTrust / 100f);
                trustBar.fillAmount = frac;
                trustBar.color = frac > 0.5f ? TrustGood : frac > 0.25f ? TrustMid : TrustBad;
            }
        }
    }
}