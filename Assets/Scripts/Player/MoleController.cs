using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Guards;
using FalseAlarm.Managers;
using FalseAlarm.Miscellaneous;

namespace FalseAlarm.Player
{
    /// <summary>
    /// Exposes mole action methods that UI buttons call directly via UnityEvents.
    /// Each method checks for malfunction deterministically before applying the action.
    /// TrustManager.ApplyMoleActionCost is always called — success=true if action ran,
    /// success=false if the device malfunctioned.
    /// </summary>
    public class MoleController : MonoBehaviour
    {
        [Header("Target references (assign in Inspector or per-partition button)")]
        [SerializeField] private PartitionController targetPartition;
        [SerializeField] private GuardAI        targetGuard;

        // ── Disable lights ────────────────────────────────────────────────────

        /// <summary>
        /// Tells the target partition to disable its lights for the configured duration.
        /// Malfunction check and TrustManager cost are handled inside PartitionController.DisableLights().
        /// </summary>
        public void DisableLights()
        {
            if (targetPartition is null)
            {
                Debug.LogWarning("[MoleController] DisableLights — no target partition assigned.");
                return;
            }

            Debug.Log($"[MoleController] Disabling lights in '{targetPartition.name}'.");
            targetPartition.DisableLights();
            AudioManager.Instance.playSFX("Deactivate");
        }

        /// <summary>
        /// Convenience overload: disable lights in a specific partition passed directly
        /// (useful when partition buttons pass themselves as an argument).
        /// </summary>
        public void DisableLights(PartitionController partition)
        {
            if (partition is null) return;
            targetPartition = partition;
            DisableLights();
        }

        // ── Order guard to investigate ────────────────────────────────────────

        /// <summary>
        /// Sends the target guard to investigate the target partition's world position.
        /// Applies a successful-action trust cost (guard order never malfunctions in MVP).
        /// </summary>
        public void OrderGuardInvestigate()
        {
            if (targetGuard is null)
            {
                Debug.LogWarning("[MoleController] OrderGuardInvestigate — no target guard assigned.");
                return;
            }

            if (targetPartition is null)
            {
                Debug.LogWarning("[MoleController] OrderGuardInvestigate — no target partition assigned.");
                return;
            }

            Vector2 destination = targetPartition.transform.position;
            Debug.Log($"[MoleController] Ordering guard to investigate '{targetPartition.name}' at {destination}.");
            targetGuard.OrderInvestigate(destination);
            TrustManager.Instance.ApplyMoleActionCost(true);
        }

        // ── Runtime setters (called by partition-select buttons) ───────────────────

        /// <summary>Sets the partition that subsequent actions will target.</summary>
        public void SetTargetPartition(PartitionController partition)  => targetPartition  = partition;

        /// <summary>Sets the guard that subsequent actions will target.</summary>
        public void SetTargetGuard(GuardAI guard) => targetGuard = guard;
    }
}