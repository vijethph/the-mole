// KnockoutController.cs
// Listens for the Space key. Performs a guaranteed knockout when ALL conditions are met:
//   1. Thief is inside a partition (PartitionController trigger).
//   2. That partition is currently DARK (mole called PartitionController.DisableLights()).
//   3. Exactly ONE guard is present in the partition.
//   4. Thief state is Normal or KnockoutWindow.
//
// On success: the guard's GuardAI is disabled (knocked out), ThiefState resets to Normal.
// The thief CANNOT carry or move knocked-out guards (spec rule — they stay in place).

using UnityEngine;
using FalseAlarm.Miscellaneous;

namespace FalseAlarm.Player
{
    [RequireComponent(typeof(ThiefController))]
    public class KnockoutController : MonoBehaviour
    {
        private PartitionController _currentPartition;
        private ThiefController _thief;

        private void Awake()
        {
            _thief = GetComponent<ThiefController>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                TryKnockout();
        }

        private void TryKnockout()
        {
            // Guard: thief must be in a known partition.
            if (_currentPartition is null)
            {
                Debug.Log("[KnockoutController] Space pressed — thief is not inside any partition.");
                return;
            }

            // Guard: thief state must allow action.
            if (_thief.CurrentState != ThiefState.Normal &&
                _thief.CurrentState != ThiefState.KnockoutWindow)
            {
                Debug.Log("[KnockoutController] Space pressed — thief state does not allow knockout.");
                return;
            }

            // Core condition: dark + exactly one guard.
            if (!_currentPartition.CanKnockout())
            {
                Debug.Log($"[KnockoutController] Conditions not met — IsDark={_currentPartition.IsDark}, GuardCount={_currentPartition.GuardCount}.");
                return;
            }

            // All conditions met — perform knockout.
            var guard = _currentPartition.GetSingleGuard();
            if (guard is null) return;

            guard.enabled = false; // disable GuardAI (guard stays in place, unconscious)
            Debug.Log($"[KnockoutController] Guard knocked out in partition '{_currentPartition.name}'.");

            _thief.ResetState(); // thief returns to Normal after successful knockout
        }

        /// <summary>
        /// Called by PartitionController.OnTriggerEnter2D / OnTriggerExit2D.
        /// Pass null when the thief exits a partition without entering another.
        /// </summary>
        public void SetCurrentPartition(PartitionController partition) => _currentPartition = partition;
    }
}
