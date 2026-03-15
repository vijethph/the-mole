using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using FalseAlarm.UI;

namespace FalseAlarm.Managers
{
    public class CameraManager : MonoBehaviour
    {
        public RoomsManager roomsManager;
        public List<ButtonCamera> buttons;
        private ButtonCamera currentActive;
        // Start is called before the first frame update
        void Start()
        {
            buttons = GetComponentsInChildren<ButtonCamera>().ToList();

            if (roomsManager is null)
                roomsManager = FindAnyObjectByType<RoomsManager>();

            if (roomsManager is null)
            {
                Debug.LogError("[CameraManager] RoomsManager not found. Camera switching disabled.");
                return;
            }

            if (buttons.Count == 0)
            {
                Debug.LogWarning("[CameraManager] No ButtonCamera children found.");
                return;
            }

            int mappedCount = Mathf.Min(buttons.Count, roomsManager.RoomCount);
            if (mappedCount == 0)
            {
                Debug.LogWarning("[CameraManager] No rooms available for camera buttons.");
                return;
            }

            //we give the index to each room at beginning to save complexity later on
            for (int i = 0; i < mappedCount; i++)
            {
                buttons[i].IndexOfRoom = i;

                ButtonCamera buttonRef = buttons[i];
                int roomIndex = i;
                if (buttonRef.button is null)
                {
                    Debug.LogWarning($"[CameraManager] ButtonCamera at index {i} is missing UnityEngine.UI.Button component.");
                    continue;
                }

                buttonRef.button.onClick.AddListener(() => setNewRoomCamera(buttonRef, roomIndex));
            }

            for (int i = mappedCount; i < buttons.Count; i++)
            {
                Debug.LogWarning($"[CameraManager] Extra ButtonCamera '{buttons[i].name}' has no mapped room and will be ignored.");
            }

            int initialButtonIndex = Mathf.Clamp(roomsManager.CurrentRoomIndex, 0, mappedCount - 1);
            currentActive = buttons[initialButtonIndex];
            currentActive.turnOnColor();
            Debug.Log($"[CameraManager] Initialized with {mappedCount} mapped buttons. Active index: {initialButtonIndex}.");

        }

        public void activateShowing()
        {
            Debug.Log("Activate Camera UI");
            StartCoroutine(appearDisappear());
        }

        public IEnumerator appearDisappear()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group is null)
            {
                Debug.LogWarning("[CameraManager] Missing CanvasGroup on camera panel.");
                yield break;
            }

            float beta = group.alpha <= Mathf.Epsilon ? 0.1f : -0.1f;
            float timer = 0f;

            while (timer <= 1f)
            {
                yield return new WaitForSeconds(0.01f);
                timer += 0.1f;
                group.alpha += beta;
            }
        }

        public void setNewRoomCamera(ButtonCamera button, int roomIndex)
        {
            if (roomsManager is null)
            {
                Debug.LogWarning("[CameraManager] Cannot switch camera: RoomsManager is missing.");
                return;
            }

            if (button is null)
            {
                Debug.LogWarning("[CameraManager] Cannot switch camera: clicked button is null.");
                return;
            }

            Debug.Log($"[CameraManager] Camera button clicked: {button.name}, room index: {roomIndex}");

            if (currentActive is not null)
                currentActive.turnOffColor();

            button.turnOnColor();
            currentActive = button;
            roomsManager.setRoom(roomIndex);
            AudioManager.Instance.playSFX("Static");
        }
    }

}
