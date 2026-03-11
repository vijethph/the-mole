using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEngine;
using FalseAlarm.Miscellaneous;
using FalseAlarm.Player;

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

            int startupIndex = 0;
            ThiefController thief = FindAnyObjectByType<ThiefController>();
            if (thief is not null)
            {
                int indexFromThiefPosition = FindRoomIndexContainingPosition(thief.transform.position);
                if (indexFromThiefPosition >= 0)
                    startupIndex = indexFromThiefPosition;
            }

            setRoom(startupIndex);
            Debug.Log($"[RoomsManager] Startup room index: {currentRoomIndex} (total rooms: {rooms.Count}).");
        }

        public void setRoom(Room room)
        {
            int roomIndex = rooms.FindIndex(x => x == room);
            if(roomIndex == -1)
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

        /// <summary>
        /// Returns the index of the first room whose Collider2D bounds contain <paramref name="worldPosition"/>.
        /// Returns -1 when no room contains the position.
        /// NOTE: Room GameObjects do not carry a Renderer, so Renderer bounds are intentionally not used.
        /// </summary>
        private int FindRoomIndexContainingPosition(Vector2 worldPosition)
        {
            for (int index = 0; index < rooms.Count; index++)
            {
                Room room = rooms[index];
                if (room is null)
                    continue;

                // First try a Collider2D directly on the Room GO, then walk children.
                Collider2D col = room.GetComponent<Collider2D>();
                if (col is null)
                    col = room.GetComponentInChildren<Collider2D>();

                if (col is null)
                {
                    Debug.LogWarning($"[RoomsManager] Room '{room.name}' has no Collider2D; cannot test bounds. Add a BoxCollider2D to the Room GameObject to enable startup-room detection.");
                    continue;
                }

                if (col.bounds.Contains(worldPosition))
                {
                    Debug.Log($"[RoomsManager] Thief is inside room '{room.name}' (index {index}).");
                    return index;
                }
            }

            Debug.LogWarning($"[RoomsManager] Thief position {worldPosition} is not inside any room collider. Defaulting to room 0.");
            return -1;
        }


    }

}