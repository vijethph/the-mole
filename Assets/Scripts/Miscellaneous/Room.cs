using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using TheMole.Guards;

namespace TheMole.Miscellaneous
{
    public class Room : MonoBehaviour
    {
        public CinemachineVirtualCamera Camera { get; set; }

        [Header("Room Targets")]
        public CameraInRoom RoomCamera;
        public PartitionController[] Partitions;
        public GuardAI[] Guards;

        void Awake()
        {
            Camera = GetComponentInChildren<CinemachineVirtualCamera>();
        }
    }
}