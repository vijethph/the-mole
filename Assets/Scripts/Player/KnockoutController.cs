using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Player;

// Listens for the Space key and performs a knockout when ALL conditions are met:
//   1. Thief's current room is dark (mole disabled the room light).
//   2. Exactly one guard is present in that room.
//   3. ThiefState is Normal or KnockoutWindow.
//
// The _currentRoom field is typed as 'object' until RoomController is created in Section 3.
// Replace 'object' with 'RoomController' and fill in TryKnockout() at that point.

namespace FalseAlarm.Player
{
    [RequireComponent(typeof(ThiefController))]
    public class KnockoutController : MonoBehaviour
    {
        // Typed as object until RoomController is defined
        private object _currentRoom;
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
            // Full logic requires RoomController.
            // Condition pattern will be:
            //   if (_currentRoom is RoomController room && room.IsDark && room.GuardCount == 1)
            //   { ... knock out room.Guards[0] ... }
            Debug.Log("[KnockoutController] Space pressed — knockout check pending RoomController.");
        }

        /// <summary>
        /// Called by RoomController when the Thief enters or exits a room trigger.
        /// Replace parameter type with RoomController .
        /// </summary>
        public void SetCurrentRoom(object room) => _currentRoom = room;
    }
}