using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FalseAlarm.Managers;

namespace FalseAlarm.UI
{
    /// <summary>
    /// Updates a TextMeshPro label to show the current trust value each frame.
    /// </summary>
    public class TrustDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private void Awake()
        {
            if (label is null)
                label = GetComponent<TMP_Text>();
        }

        private void Update()
        {
            if (TrustManager.Instance is not null && label is not null)
                label.text = $"Trust: {TrustManager.Instance.CurrentTrust}";
        }
    }
}