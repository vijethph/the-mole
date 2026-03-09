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
            var room = roomsManager.GetCurrentRoom();
            if (room is not null) mole.DisableCamera(room.RoomCamera);
        }

        // Wired to Btn_DisableLights onClick
        // If multiple partitions exist, you can add a partition index selector.
        public void OnDisableLightsClicked()
        {
            var room = roomsManager.GetCurrentRoom();
            if (room is not null && room.Partitions.Length > 0)
                mole.DisablePartitionLights(room.Partitions[0]);
        }

        // Wired to Btn_OrderGuard onClick
        // Uses the first guard in the current room and sends them to the room centre.
        public void OnOrderGuardClicked()
        {
            var room = roomsManager.GetCurrentRoom();
            if (room is not null && room.Guards.Length > 0)
                mole.OrderGuard(room.Guards[0], room.transform.position);
        }

        // Wired to Btn_RaiseAlarm onClick
        public void OnRaiseAlarmClicked()
        {
            var room = roomsManager.GetCurrentRoom();
            if (room is not null)
                mole.RaiseAlarm(room.transform.position);
        }
    }
}