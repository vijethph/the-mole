using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEngine;
using FalseAlarm.Miscellaneous;

namespace FalseAlarm.Managers
{
    public class RoomsManager : MonoBehaviour
    {
        [SerializeField]
        private List<Room> rooms;
        [SerializeField] private int currentRoomIndex;
        private CinemachineVirtualCamera currentRoom;

        public int CurrentRoomIndex => currentRoomIndex;
        public int RoomCount => rooms?.Count ?? 0;


        // Start is called before the first frame update
        void Start()
        {
            rooms = GetComponentsInChildren<Room>().ToList();

            if (rooms.Count == 0)
            {
                Debug.LogError("[RoomsManager] No Room components found in children.");
                return;
            }

            for (int index = 0; index < rooms.Count; index++)
            {
                Room room = rooms[index];
                if (room?.Camera is null)
                {
                    Debug.LogWarning($"[RoomsManager] Room index {index} has no CinemachineVirtualCamera.");
                    continue;
                }

                room.Camera.Priority = 0;
            }

            // Always start with the first room (index 0 = Room_EntryHall).
            // The Cinemachine Brain will immediately lock to its virtual camera.
            setRoom(0);
            Debug.Log($"[RoomsManager] Startup room: '{rooms[0].name}' (total rooms: {rooms.Count}).");
        }

        public void setRoom(Room room)
        {
            int roomIndex = rooms.FindIndex(x => x == room);
            if (roomIndex == -1)
            {
                Debug.LogError("NO ROOM TO CHANGE TO");
                return;
            }
            setRoom(roomIndex);
        }

        public void setRoom(int i)
        {
            if (rooms is null || rooms.Count == 0)
            {
                Debug.LogWarning("[RoomsManager] Cannot set room: room list is empty.");
                return;
            }

            if (i < 0 || i >= rooms.Count)
            {
                Debug.LogWarning($"[RoomsManager] Invalid room index {i}. Valid range: 0..{rooms.Count - 1}.");
                return;
            }

            Room targetRoom = rooms[i];
            if (targetRoom?.Camera is null)
            {
                Debug.LogWarning($"[RoomsManager] Cannot set room {i}: missing CinemachineVirtualCamera.");
                return;
            }

            Debug.Log($"[RoomsManager] Switching to room index {i}: {targetRoom.name}");

            if (currentRoom is not null)
                currentRoom.Priority = 0;

            currentRoom = targetRoom.Camera;
            currentRoom.Priority = 10;
            currentRoomIndex = i;

            Debug.Log($"[RoomsManager] Active camera: {currentRoom.name}, priority: {currentRoom.Priority}");
        }

        public Room GetCurrentRoom()
        {
            return rooms is not null && rooms.Count > 0 ? rooms[currentRoomIndex] : null;
        }




    }

}