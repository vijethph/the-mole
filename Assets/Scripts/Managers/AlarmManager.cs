using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using FalseAlarm.Guards;


namespace FalseAlarm.Managers
{
    /// <summary>
    /// Binary alarm manager — Idle or Active.
    /// On alarm all guards sprint to the alarm world position, search for
    /// <see cref="guardSearchDuration"/> seconds, then resume patrol automatically.
    /// </summary>
    public class AlarmManager : MonoBehaviour
    {
        public static AlarmManager Instance { get; private set; }

        public enum AlarmState { Idle, Active }
        public AlarmState CurrentState { get; private set; } = AlarmState.Idle;

        [Tooltip("How long guards search at the alarm source before resuming patrol. Spec default: 3s.")]
        [SerializeField] private float guardSearchDuration = 3f;

        /// <summary>Fired when alarm state changes. Subscribers receive the new state.</summary>
        public event Action<AlarmState> OnAlarmChanged;

        private void Awake()
        {
            if (Instance is null) Instance = this;
            else Destroy(gameObject);
        }

        /// <summary>
        /// Raises a global alarm at <paramref name="worldPosition"/>.
        /// All guards immediately sprint there and search for <see cref="guardSearchDuration"/> seconds.
        /// Call from LaserTrap (no trust cost) or Mole RaiseAlarm action (caller applies trust cost).
        /// </summary>
        public void RaiseAlarm(Vector2 worldPosition)
        {
            CurrentState = AlarmState.Active;
            Debug.Log($"[AlarmManager] Alarm raised at {worldPosition}");
            OnAlarmChanged?.Invoke(CurrentState);
            AudioManager.Instance.playSFX("Alarm");
            foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsSortMode.None))
                guard.RespondToAlarm(worldPosition, guardSearchDuration);
        }

        /// <summary>Resets alarm to Idle. Called by GameManager on floor restart.</summary>
        public void ResetAlarm()
        {
            CurrentState = AlarmState.Idle;
            OnAlarmChanged?.Invoke(CurrentState);
        }
    }
}