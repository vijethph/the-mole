using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Player;
using FalseAlarm.Miscellaneous;
using FalseAlarm.Guards;
using FalseAlarm.Managers;

namespace FalseAlarm.UI
{
    /// <summary>
    /// Mediates between the mole admin console UI buttons and Mole action methods.
    /// Assign in Inspector: Mole reference + RoomsManager reference.
    /// </summary>
    public class MoleActionPanel : MonoBehaviour
    {
        [SerializeField] private Mole mole;
        [SerializeField] private RoomsManager roomsManager;

        // Wired to Btn_DisableCamera onClick
        public void OnDisableCameraClicked()
        {
            AudioManager.Instance.playSFX("ActivateButton");
            if (!TryGetCurrentRoom("DisableCamera", out Room room))
            {
                return;
            }

            Debug.Log($"[MoleActionPanel] DisableCamera targeting room '{room.name}'.");
            mole.DisableCamera(room.RoomCamera);
        }

        // Wired to Btn_DisableLights onClick
        // If multiple partitions exist, this applies to all assigned partitions.
        public void OnDisableLightsClicked()
        {
            AudioManager.Instance.playSFX("ActivateButton");
            if (!TryGetCurrentRoom("DisableLights", out Room room))
            {
                return;
            }

            if (room.Partitions is null || room.Partitions.Length == 0)
            {
                Debug.LogWarning($"[MoleActionPanel] DisableLights: room '{room.name}' has no partitions assigned.");
                return;
            }

            Debug.Log($"[MoleActionPanel] DisableLights targeting room '{room.name}' ({room.Partitions.Length} partition(s)).");
            foreach (PartitionController partition in room.Partitions)
            {
                mole.DisablePartitionLights(partition);
            }
        }

        // Wired to Btn_OrderGuard onClick
        // Uses the first guard in the current room and sends them to the room centre.
        public void OnOrderGuardClicked()
        {
            AudioManager.Instance.playSFX("ActivateButton");

            if (!TryGetCurrentRoom("OrderGuard", out Room room))
            {
                return;
            }

            if (room.Guards is null || room.Guards.Length == 0)
            {
                Debug.LogWarning($"[MoleActionPanel] OrderGuard: room '{room.name}' has no guards assigned.");
                return;
            }

            Debug.Log($"[MoleActionPanel] OrderGuard targeting room '{room.name}', guard '{room.Guards[0].name}'.");
            mole.OrderGuard(room.Guards[0], room.transform.position);
        }

        // Wired to Btn_RaiseAlarm onClick
        public void OnRaiseAlarmClicked()
        {
            AudioManager.Instance.playSFX("ActivateButton");

            if (!TryGetCurrentRoom("RaiseAlarm", out Room room))
            {
                return;
            }

            Debug.Log($"[MoleActionPanel] RaiseAlarm targeting room '{room.name}'.");
            mole.RaiseAlarm(room.transform.position);
        }

        private bool TryGetCurrentRoom(string actionName, out Room room)
        {
            room = null;

            if (mole is null)
            {
                Debug.LogWarning($"[MoleActionPanel] {actionName}: 'mole' reference is not assigned.");
                return false;
            }

            if (roomsManager is null)
            {
                Debug.LogWarning($"[MoleActionPanel] {actionName}: 'roomsManager' reference is not assigned.");
                return false;
            }

            room = roomsManager.GetCurrentRoom();
            if (room is null)
            {
                Debug.LogWarning($"[MoleActionPanel] {actionName}: no current room.");
                return false;
            }

            return true;
        }
    }
}