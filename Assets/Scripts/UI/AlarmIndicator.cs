using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FalseAlarm.Managers;

namespace FalseAlarm.UI
{
    /// <summary>
    /// Colours a UI Image to reflect the current alarm state.
    /// Green = Idle, Orange = Partial (current impl), Red = Active / Active.
    /// Subscribes to AlarmManager.OnAlarmChanged.
    /// </summary>
    public class AlarmIndicator : MonoBehaviour
    {
        [SerializeField] private Image indicatorImage;

        private static readonly Color ColorIdle    = new Color(0.18f, 0.80f, 0.18f); // green
        private static readonly Color ColorActive    = new Color(0.90f, 0.10f, 0.10f); // red

        private void Start()
        {
            if (indicatorImage is null)
                indicatorImage = GetComponent<Image>();

            if (AlarmManager.Instance is not null)
                AlarmManager.Instance.OnAlarmChanged += UpdateColour;

            UpdateColour(AlarmManager.AlarmState.Idle);
        }

        private void OnDestroy()
        {
            if (AlarmManager.Instance is not null)
                AlarmManager.Instance.OnAlarmChanged -= UpdateColour;
        }

        private void UpdateColour(AlarmManager.AlarmState state)
        {
            if (indicatorImage is null) return;

            indicatorImage.color = state switch
            {
                AlarmManager.AlarmState.Active  => ColorActive,
                _                               => ColorIdle
            };
        }
    }
}