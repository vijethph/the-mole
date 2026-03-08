using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Managers;

// Fires OnExitReached on GameManager when the Thief walks onto the exit zone.
// GameManager will reject the exit if the safe has not been opened yet.

namespace FalseAlarm.Interactables
{
    public class ExitTrigger : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Thief"))
                GameManager.Instance.OnExitReached();
        }
    }
}