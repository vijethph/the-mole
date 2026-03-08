using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;


namespace FalseAlarm.Managers
{
    /// <summary>Tracks the floor-wide alarm level and notifies guards when it changes.</summary>
    public class AlarmManager : MonoBehaviour
    {
        public static AlarmManager Instance { get; private set; }

        public enum AlarmState { Idle, Partial, Full }

        public AlarmState CurrentState { get; private set; } = AlarmState.Idle;

        /// <summary>Fired whenever the alarm level changes. Guards subscribe to this.</summary>
        public event Action<AlarmState> OnAlarmChanged;

        private void Awake()
        {
            if (Instance is null)
                Instance = this;
            else
                Destroy(gameObject);
        }

        /// <summary>
        /// Raises alarm by one level (Idle -> Partial -> Full).
        /// Called by GuardAI and SecurityCamera on Thief detection.
        /// </summary>
        public void EscalateAlarm()
        {
            CurrentState = CurrentState switch
            {
                AlarmState.Idle    => AlarmState.Partial,
                AlarmState.Partial => AlarmState.Full,
                _                  => CurrentState
            };

            Debug.Log($"[AlarmManager] Alarm escalated to {CurrentState}");
            OnAlarmChanged?.Invoke(CurrentState);
        }

        /// <summary>Resets alarm to Idle. Call at floor start / restart.</summary>
        public void ResetAlarm()
        {
            CurrentState = AlarmState.Idle;
            OnAlarmChanged?.Invoke(CurrentState);
        }
    }
}