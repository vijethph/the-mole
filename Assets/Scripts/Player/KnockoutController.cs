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
using FalseAlarm.Managers;
using FalseAlarm.Guards;

namespace FalseAlarm.Player
{
    [RequireComponent(typeof(ThiefController))]
    public class KnockoutController : MonoBehaviour
    {
        private PartitionController _currentPartition;
        private ThiefController _thief;

        [Header("Caught Window")]
        [SerializeField] private float knockoutFallbackRadius = 1.5f;

        public PartitionController CurrentPartition => _currentPartition;

        private void Awake()
        {
            _thief = GetComponent<ThiefController>();
        }

        private void Update()
        {
            TryAutoResolveCaughtWindow();

            if (Input.GetKeyDown(KeyCode.Space))
                TryKnockout();
        }

        private void TryAutoResolveCaughtWindow()
        {
            if (_thief is null)
                return;

            if (_thief.CurrentState != ThiefState.KnockoutWindow)
                return;

            if (_currentPartition is null)
                TryResolveCurrentPartition();

            if (_currentPartition is null)
                return;

            if (_currentPartition.GuardCount <= 1)
                return;


            GameManager.Instance?.OnThiefCaughtGameOver();
        }

        private void TryKnockout()
        {
            if (_currentPartition is null && _thief.CurrentState == ThiefState.KnockoutWindow)
                TryResolveCurrentPartition();

            if (TryHandleMissingPartitionInKnockoutWindow())
                return;

            if (!IsThiefStateEligible())
            {
                Debug.Log("[KnockoutController] Space pressed — thief state does not allow knockout.");
                return;
            }

            if (_currentPartition.GuardCount > 1)
            {
                Debug.Log($"[KnockoutController] {_currentPartition.GuardCount} guards present — game over.");
                GameManager.Instance?.OnThiefCaughtGameOver();
                return;
            }

            bool isCaughtKnockoutWindow = _thief.CurrentState == ThiefState.KnockoutWindow;

            if (isCaughtKnockoutWindow)
            {
                if (_currentPartition.GuardCount != 1)
                {
                    Debug.Log($"[KnockoutController] Knockout window active but guard count is {_currentPartition.GuardCount}.");
                    return;
                }

                if (!TryKnockoutSingleGuard())
                    return;

                GameManager.Instance?.OnThiefKnockoutRestart();
                return;
            }

            // Core condition: dark + exactly one guard.
            if (!_currentPartition.CanKnockout())
            {
                Debug.Log($"[KnockoutController] Conditions not met — IsDark={_currentPartition.IsDark}, GuardCount={_currentPartition.GuardCount}.");
                return;
            }

            if (!TryKnockoutSingleGuard())
                return;

            _thief.ResetState(); // normal stealth knockout path
        }

        private bool TryHandleMissingPartitionInKnockoutWindow()
        {
            if (_currentPartition is not null)
                return false;

            if (_thief.CurrentState == ThiefState.KnockoutWindow && TryKnockoutNearestGuardInWindow())
            {
                GameManager.Instance?.OnThiefKnockoutRestart();
                return true;
            }

            Debug.Log("[KnockoutController] Space pressed — thief is not inside any partition.");
            return true;
        }

        private bool IsThiefStateEligible() =>
            _thief.CurrentState == ThiefState.Normal || _thief.CurrentState == ThiefState.KnockoutWindow;

        private bool TryKnockoutSingleGuard()
        {
            var guard = _currentPartition.GetSingleGuard();
            if (guard is null)
                return false;

            guard.enabled = false;
            Debug.Log($"[KnockoutController] Guard knocked out in partition '{_currentPartition.name}'.");
            return true;
        }

        private bool TryKnockoutNearestGuardInWindow()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, knockoutFallbackRadius);
            GuardAI nearestGuard = null;
            float nearestDistance = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                if (!hit.CompareTag("Guard"))
                    continue;

                GuardAI guard = hit.GetComponent<GuardAI>();
                if (guard is null || !guard.enabled)
                    continue;

                float distance = Vector2.Distance(transform.position, guard.transform.position);
                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestGuard = guard;
            }

            if (nearestGuard is null)
                return false;

            nearestGuard.enabled = false;
            Debug.Log($"[KnockoutController] Guard knocked out via caught-window fallback near '{nearestGuard.name}'.");
            return true;
        }

        private void TryResolveCurrentPartition()
        {
            Collider2D[] overlaps = Physics2D.OverlapPointAll(transform.position);
            PartitionController firstPartition = null;

            foreach (Collider2D overlap in overlaps)
            {
                PartitionController partition = overlap.GetComponent<PartitionController>() ?? overlap.GetComponentInParent<PartitionController>();
                if (partition is null)
                    continue;

                firstPartition ??= partition;

                if (partition.GuardCount == 1)
                {
                    _currentPartition = partition;
                    return;
                }
            }

            if (firstPartition is not null)
                _currentPartition = firstPartition;
        }

        /// <summary>
        /// Called by PartitionController.OnTriggerEnter2D / OnTriggerExit2D.
        /// Pass null when the thief exits a partition without entering another.
        /// </summary>
        public void SetCurrentPartition(PartitionController partition)
        {
            if (_thief is null)
                _thief = GetComponent<ThiefController>();

            if (partition is null &&
                _currentPartition is not null &&
                _thief is not null &&
                (_thief.CurrentState == ThiefState.Caught || _thief.CurrentState == ThiefState.KnockoutWindow))
            {
                return;
            }

            _currentPartition = partition;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 1f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, knockoutFallbackRadius);
        }
    }
}
