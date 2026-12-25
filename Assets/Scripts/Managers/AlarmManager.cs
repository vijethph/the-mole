using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using TheMole.Guards;


namespace TheMole.Managers
{
    /// <summary>
    /// Binary alarm manager — Idle or Active.
    /// On alarm all guards sprint to the nearest active alarm position, sweep
    /// the area searching, then resume patrol. The alarm auto-resets to Idle
    /// once every dispatched guard has reported its search complete (with a
    /// watchdog so a single stuck guard cannot wedge the alarm forever).
    /// </summary>
    public class AlarmManager : MonoBehaviour
    {
        public static AlarmManager Instance { get; private set; }

        public enum AlarmState { Idle, Active }
        public AlarmState CurrentState { get; private set; } = AlarmState.Idle;

        [Tooltip("How long guards search at the alarm source before resuming patrol. Spec default: 3s.")]
        [SerializeField] private float guardSearchDuration = 3f;

        [Tooltip("Seconds after the last alarm before the watchdog forces the alarm back to Idle.")]
        [SerializeField] private float alarmWatchdogSeconds = 25f;

        private readonly List<(Vector2 Position, float RaisedAt)> _activeAlarms = new();
        private readonly HashSet<GuardAI> _dispatchedGuards = new();
        private Coroutine _watchdog;

        /// <summary>Fired when alarm state changes. Subscribers receive the new state.</summary>
        public event Action<AlarmState> OnAlarmChanged;

        /// <summary>Alarm positions raised since the last reset. Guards respond nearest-first.</summary>
        public IReadOnlyList<Vector2> ActiveAlarmPositions
        {
            get
            {
                var positions = new List<Vector2>(_activeAlarms.Count);
                foreach (var (pos, _) in _activeAlarms)
                    positions.Add(pos);
                return positions;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Raises a global alarm at <paramref name="worldPosition"/>.
        /// All guards immediately sprint there and search for <see cref="guardSearchDuration"/> seconds.
        /// Call from LaserTrap (no trust cost) or Mole RaiseAlarm action (caller applies trust cost).
        /// </summary>
        public void RaiseAlarm(Vector2 worldPosition)
        {
            CurrentState = AlarmState.Active;
            _activeAlarms.Add((worldPosition, Time.time));
            OnAlarmChanged?.Invoke(CurrentState);
            AudioManager.Instance?.playSFX("Alarm");

            _dispatchedGuards.Clear();
            foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsSortMode.None))
            {
                if (!guard.enabled) continue; // e.g. knocked out — cannot respond
                _dispatchedGuards.Add(guard);
                guard.RespondToAlarm(worldPosition, guardSearchDuration);
            }

            if (_watchdog is not null) StopCoroutine(_watchdog);
            _watchdog = StartCoroutine(Watchdog());
        }

        /// <summary>Called by guards when their alarm search finishes.</summary>
        public void NotifyGuardSearchComplete(GuardAI guard)
        {
            _dispatchedGuards.Remove(guard);
            if (_dispatchedGuards.Count == 0 && CurrentState == AlarmState.Active)
                EndAlarm();
        }

        private IEnumerator Watchdog()
        {
            yield return new WaitForSeconds(alarmWatchdogSeconds);
            if (CurrentState == AlarmState.Active)
                EndAlarm();
        }

        private void EndAlarm()
        {
            CurrentState = AlarmState.Idle;
            _activeAlarms.Clear();
            _dispatchedGuards.Clear();
            if (_watchdog is not null) { StopCoroutine(_watchdog); _watchdog = null; }
            OnAlarmChanged?.Invoke(CurrentState);
        }

        /// <summary>Resets alarm to Idle. Called by GameManager on floor restart.</summary>
        public void ResetAlarm()
        {
            _activeAlarms.Clear();
            _dispatchedGuards.Clear();
            if (_watchdog is not null) { StopCoroutine(_watchdog); _watchdog = null; }
            if (CurrentState != AlarmState.Idle)
            {
                CurrentState = AlarmState.Idle;
                OnAlarmChanged?.Invoke(CurrentState);
            }
        }
    }
}
