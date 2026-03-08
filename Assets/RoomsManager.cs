using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEngine;

public class RoomsManager : MonoBehaviour
{
    [SerializeField]
    private List<Room> rooms;
    CinemachineVirtualCamera currentRoom;
    // Start is called before the first frame update
    void Awake()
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
        currentRoom.Priority = 0;
        CinemachineVirtualCamera current = rooms[i].Camera;
        current.Priority = 10;
    }

    
}
