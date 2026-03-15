using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using FalseAlarm.Guards;
using FalseAlarm.Managers;
using FalseAlarm.Player;

// Attached to the trigger collider that defines a partition's bounds.
// Tracks which guards are currently inside and whether the partition lights are on.
//
// Dependencies on KnockoutController:
//   KnockoutController.SetCurrentPartition(PartitionController) is called from OnTriggerEnter2D / OnTriggerExit2D
//   so the thief always knows which partition it's in.
//
// Inspector setup:
//   - Attach to a GameObject with a BoxCollider2D set as trigger (the partition zone).
//   - Assign partitionLights[] — all Light2D components that represent this partition's ceiling lights.
//   - Optionally assign a darkOverlay SpriteRenderer that covers the partition when dark.
//   - Set lightsAreMalfunctioning = true in level data if mole light-disable should fail.

namespace FalseAlarm.Miscellaneous
{
    public class PartitionController : MonoBehaviour
    {
        [Header("Lights")]
        [SerializeField] private Light2D[] partitionLights;
        [SerializeField] private SpriteRenderer darkOverlay;
        [SerializeField] private bool lightsAreMalfunctioning;

        [Header("Disable Duration (seconds)")]
        [SerializeField] private float lightDisableDuration = 10f;

        /// <summary>True when the partition lights are currently off.</summary>
        public bool IsDark { get; private set; }

        /// <summary>Number of guards currently inside this partition's trigger zone.</summary>
        public int GuardCount => _guardsInPartition.Count;

        private readonly List<GuardAI> _guardsInPartition = new();
        private Coroutine _lightsCoroutine;

        // ──────────────────────────────────────────────
        // Trigger tracking — guards and thief entering/leaving the partition
        // ──────────────────────────────────────────────

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Track guards inside the partition for the knockout-in-darkness check.
            if (other.CompareTag("Guard"))
            {
                GuardAI guard = other.GetComponent<GuardAI>();
                if (guard is not null && !_guardsInPartition.Contains(guard))
                    _guardsInPartition.Add(guard);
            }

            // Tell the KnockoutController which partition the thief is in.
            if (other.CompareTag("Thief"))
            {
                KnockoutController ko = other.GetComponent<KnockoutController>();
                if (ko is not null)
                    ko.SetCurrentPartition(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Guard"))
            {
                GuardAI guard = other.GetComponent<GuardAI>();
                if (guard is not null)
                    _guardsInPartition.Remove(guard);
            }

            // When the thief leaves, clear its partition reference.
            if (other.CompareTag("Thief"))
            {
                KnockoutController ko = other.GetComponent<KnockoutController>();
                if (ko is not null && ko.CurrentPartition == this)
                    ko.SetCurrentPartition(null);
            }
        }

        // ──────────────────────────────────────────────
        // Light control — called by Mole actions
        // ──────────────────────────────────────────────

        /// <summary>
        /// Temporarily disables this partition's lights for <see cref="lightDisableDuration"/> seconds.
        /// If <see cref="lightsAreMalfunctioning"/> is true the command deterministically fails and
        /// the heavier trust penalty is applied.
        /// </summary>
        public void DisableLights()
        {
            if (lightsAreMalfunctioning)
            {
                GameManager.Instance.OnMalfunctionDetected("Lights");
                TrustManager.Instance.ApplyMoleActionCost(false); // failed action — high penalty
                return;
            }

            // Cancel any in-progress restore so a double-disable just extends the timer.
            if (_lightsCoroutine is not null)
                StopCoroutine(_lightsCoroutine);

            _lightsCoroutine = StartCoroutine(DisableLightsCoroutine());
            TrustManager.Instance.ApplyMoleActionCost(true); // successful action — low penalty
        }

        private IEnumerator DisableLightsCoroutine()
        {
            SetLightsOn(false);
            yield return new WaitForSeconds(lightDisableDuration);
            SetLightsOn(true);
            _lightsCoroutine = null;
        }

        /// <summary>Directly sets light state. Used by DisableLights coroutine and level reset.</summary>
        public void SetLightsOn(bool on)
        {
            IsDark = !on;

            foreach (Light2D light in partitionLights)
            {
                if (light is not null)
                    light.enabled = on;
            }

            if (darkOverlay is not null)
                darkOverlay.enabled = !on;
        }

        // ──────────────────────────────────────────────
        // Knockout query — used by KnockoutController
        // ──────────────────────────────────────────────

        /// <summary>
        /// Returns true when the knockout-in-darkness conditions are exactly met:
        /// partition is dark AND exactly one guard is present.
        /// </summary>
        public bool CanKnockout() => IsDark && _guardsInPartition.Count == 1;

        /// <summary>Returns the single guard to knock out. Call only after CanKnockout() == true.</summary>
        public GuardAI GetSingleGuard() => _guardsInPartition.Count == 1 ? _guardsInPartition[0] : null;

        // ──────────────────────────────────────────────
        // Floor reset
        // ──────────────────────────────────────────────

        /// <summary>Restores partition to its default state. Called by GameManager on floor restart.</summary>
        public void ResetPartition()
        {
            if (_lightsCoroutine is not null)
            {
                StopCoroutine(_lightsCoroutine);
                _lightsCoroutine = null;
            }

            _guardsInPartition.Clear();
            SetLightsOn(true);
        }
    }
}
