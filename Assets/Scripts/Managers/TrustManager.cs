using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Singleton that tracks the Mole's trust/suspicion level for the current floor.
//
// Trust starts at 100 and decrements whenever the Mole issues a command:
// Events that change trust:
//   Successful mole action:          trust -= successCost  (default 5)
//   Failed/malfunctioning action:    trust -= failureCost  (default 25)
//   Mole manually raises alarm:      trust -= moleRaisedAlarmCost (default 15)
// When trust reaches 0 the Mole is "caught" → GameManager.TriggerMoleRaid() is called.
// Trust is reset to startingTrust at the start of each floor via ResetTrust().

namespace FalseAlarm.Managers
{
    public class TrustManager : MonoBehaviour
    {
        public static TrustManager Instance { get; private set; }

        [Header("Trust Settings")]
        [SerializeField] private int startingTrust = 100;
        [SerializeField] private int successCost    = 5;
        [SerializeField] private int failureCost    = 25;
        [SerializeField] private int moleRaisedAlarmCost = 15;

        public int CurrentTrust { get; private set; }

        private void Awake()
        {
            if (Instance is null)
            {
                Instance = this;
                CurrentTrust = startingTrust;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Decrement trust based on whether the Mole's action succeeded.
        /// Pass <c>true</c> for a normal successful command (-5 default).
        /// Pass <c>false</c> for a malfunctioning device (-25 default).
        /// </summary>
        public void ApplyMoleActionCost(bool success)
        {
            int cost = success ? successCost : failureCost;
            CurrentTrust = Mathf.Max(0, CurrentTrust - cost);

            Debug.Log($"[TrustManager] Trust -{cost} ({(success ? "success" : "malfunction")}) → {CurrentTrust}");

            if (CurrentTrust == 0)
                OnTrustDepleted();
        }

        /// <summary>
        /// Decrements trust by the mole-raised-alarm cost (default -15).
        /// Call this from the Mole's RaiseAlarm action — NOT from LaserTrap (traps have no trust cost).
        /// </summary>
        public void ApplyAlarmCost()
        {
            CurrentTrust = Mathf.Max(0, CurrentTrust - moleRaisedAlarmCost);
            Debug.Log($"[TrustManager] Trust -{moleRaisedAlarmCost} (mole raised alarm) → {CurrentTrust}");

            if (CurrentTrust == 0)
                OnTrustDepleted();
        }

        /// <summary>
        /// Resets trust to the starting value. Call this on floor load/restart.
        /// </summary>
        public void ResetTrust()
        {
            CurrentTrust = startingTrust;
            Debug.Log("[TrustManager] Trust reset to " + CurrentTrust);
        }

        private void OnTrustDepleted()
        {
            Debug.Log("[TrustManager] Trust reached 0 — triggering Mole raid.");
            GameManager.Instance.TriggerMoleRaid();
        }
    }
}
