using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
public class Room: MonoBehaviour
{
    public CinemachineVirtualCamera Camera {get ; set;}

    void Awake()
    {
        Camera = GetComponentInChildren<CinemachineVirtualCamera>();
    }
}