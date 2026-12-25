using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using TheMole.Managers;
using TheMole.Miscellaneous;
using TheMole.Guards;
using TheMole.UI;


namespace TheMole.Player
{
    public class Mole : BasePlayer
    {
        [SerializeField] private List<GameObject> associatedMoleObjects = new List<GameObject>(); //list of all objects/button associated with th emole so we can deactivate them

        [Header("Mole View Lighting")]
        [SerializeField, Range(0f, 1f)] private float moleGlobalLightIntensity = 0.25f;

        private RoomsManager roomsManager;

        protected override void Awake()
        {
            intesityOfGlobal = Mathf.Clamp01(moleGlobalLightIntensity);
            base.Awake();
            roomsManager = FindAnyObjectByType<RoomsManager>();
        }

        public override void setUp()
        {
            base.setUp();
            // Unity fake-null: a destroyed UI object (e.g. a self-destructing intro
            // card) must not abort the whole activation pass.
            foreach (GameObject obj in associatedMoleObjects)
            {
                if (obj == null)
                    continue;

                obj.SetActive(true);
            }
            roomsManager.setRoom(roomsManager.GetCurrentRoom());
            Debug.Log("Entering Mole Setup");
        }
        public override void block()
        {
            base.block();

            foreach (GameObject obj in associatedMoleObjects)
            {
                if (obj == null)
                    continue;

                if (obj.GetComponentInChildren<ButtonChangeCharacter>(true) is not null)
                    continue;

                obj.SetActive(false);
            }
        }

        [Header("Camera Disable")]
        [SerializeField] private float cameraDisableDuration = 10f;

        /// <summary>
        /// Mole action: disable the currently-viewed camera.
        /// Pass the CameraInRoom component of the targeted camera.
        /// </summary>
        public void DisableCamera(CameraInRoom camera)
        {
            if (camera is null) return;
            camera.DisableForDuration(cameraDisableDuration);
        }

        /// <summary>
        /// Mole action: disable lights in a partition.
        /// Pass the PartitionController for the target partition.
        /// </summary>
        public void DisablePartitionLights(PartitionController partition)
        {
            if (partition is null) return;
            partition.DisableLights(); // PartitionController handles trust cost internally
        }

        /// <summary>
        /// Mole action: order a specific guard to investigate a world position.
        /// Calls GuardAI.OrderInvestigate(); trust cost applied here.
        /// </summary>
        public void OrderGuard(GuardAI guard, Vector2 targetPosition)
        {
            if (guard is null) return;
            guard.OrderInvestigate(targetPosition);
            TrustManager.Instance.ApplyMoleActionCost(true); // -5 trust
        }

        /// <summary>
        /// Mole action: manually raise a global alarm at a world position.
        /// Trust cost is the alarm-specific -15 (not the standard -5 or -25).
        /// </summary>
        public void RaiseAlarm(Vector2 worldPosition)
        {
            AlarmManager.Instance.RaiseAlarm(worldPosition);
            TrustManager.Instance.ApplyAlarmCost(); // -15 trust
        }

        [Header("Action Settings")]
        [SerializeField] private Vector2 orderGuardTargetOffset = Vector2.zero;

        // Reference to RoomsManager — assign in Inspector or find at Start
        [SerializeField] private RoomsManager _roomsManager;

        private void Start()
        {
            // ...existing code...
            if (_roomsManager == null)
                _roomsManager = FindAnyObjectByType<RoomsManager>();
        }

        // ─── Zero-parameter wrappers — these WILL appear in the OnClick dropdown ───

        /// <summary>Disables the security camera in the currently viewed room.</summary>
        public void DisableCameraInCurrentRoom()
        {
            Room room = _roomsManager?.GetCurrentRoom();
            if (room == null || room.RoomCamera == null)
            {
                Debug.LogWarning("[Mole] No camera found in current room.");
                return;
            }
            DisableCamera(room.RoomCamera);
        }

        /// <summary>Disables lights in ALL partitions of the currently viewed room.</summary>
        public void DisableLightsInCurrentRoom()
        {
            Room room = _roomsManager?.GetCurrentRoom();
            if (room == null || room.Partitions == null || room.Partitions.Length == 0)
            {
                Debug.LogWarning("[Mole] No partitions found in current room.");
                return;
            }
            foreach (PartitionController partition in room.Partitions)
                DisablePartitionLights(partition);
        }

        /// <summary>Orders the first guard in the currently viewed room to investigate the room centre.</summary>
        public void OrderGuardInCurrentRoom()
        {
            Room room = _roomsManager?.GetCurrentRoom();
            if (room == null || room.Guards == null || room.Guards.Length == 0)
            {
                Debug.LogWarning("[Mole] No guards assigned to current room.");
                return;
            }
            // Order the first guard; expand to all guards if design changes
            Vector2 target = (Vector2)room.transform.position + orderGuardTargetOffset;
            OrderGuard(room.Guards[0], target);
        }

        /// <summary>Raises a global alarm at the currently viewed room's position.</summary>
        public void RaiseAlarmInCurrentRoom()
        {
            Room room = _roomsManager?.GetCurrentRoom();
            Vector2 position = room != null
                ? (Vector2)room.transform.position
                : (Vector2)transform.position;
            RaiseAlarm(position);
        }

    }
}