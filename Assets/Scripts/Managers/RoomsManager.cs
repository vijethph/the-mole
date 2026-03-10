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
        CinemachineVirtualCamera currentRoom;



        // Start is called before the first frame update
        void Start()
        {
            rooms = GetComponentsInChildren<Room>().ToList();
            currentRoom = rooms[0].Camera;
            currentRoom.Priority = 10;
        }

        // Update is called once per frame
        void Update()
        {

        }

        public void setRoom(int i)
        {
            Debug.Log($"Entering setup Room in Room Manager: {i}");

            currentRoom.Priority = 0;
            currentRoom = rooms[i].Camera;
            currentRoom.Priority = 10;
            currentRoomIndex = i;
        }

        private Room _currentRoomRef;

        public Room GetCurrentRoom()
        {
            return rooms.Count > 0 ? rooms[currentRoomIndex] : null;
        }


    }

}