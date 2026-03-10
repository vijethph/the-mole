using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Managers;
using FalseAlarm.Player;

namespace FalseAlarm.Interactables
{
    /// <summary>
    /// Trigger-based laser trap. Escalates the alarm when the Thief walks through it.
    /// Attach to a GameObject that has a Collider2D set as Is Trigger.
    /// </summary>
    public class LaserTrap : MonoBehaviour
    {
        // Optional: set true in Inspector to disable this trap (e.g. camera already disabled it).
        [SerializeField] private bool isDisabled;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isDisabled) return;
            if (!other.CompareTag("Thief")) return;

            Debug.Log("[LaserTrap] Thief triggered laser trap — raising alarm at trap position.");
            // Trap alarms: pass world position, NO trust cost (spec rule).
            AlarmManager.Instance.RaiseAlarm(transform.position);
        }
    }
}