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
        ButtonCamera currentActive;
        // Start is called before the first frame update
        void Start()
        {
            buttons = GetComponentsInChildren<ButtonCamera>().ToList();

            //we give the index to each room at beginning to save complexity later on
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].IndexOfRoom = i;
            }

            currentActive = buttons[0];
            currentActive.turnOnColor();
            roomsManager = FindAnyObjectByType<RoomsManager>();
            foreach (ButtonCamera b in buttons)
            {
                b.button.onClick.AddListener(() => setNewRoomCamera(b, b.IndexOfRoom));
            }
        }

        // Update is called once per frame
        void Update()
        {

        }

        public void activateShowing()
        {
            Debug.Log("Activate Camera UI");
            StartCoroutine(appearDisappear());
        }

        public IEnumerator appearDisappear()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            float beta = group.alpha == 0 ? 0.1f : -0.1f;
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
            Debug.Log("Entered camera manager");
            currentActive.turnOffColor();
            button.turnOnColor();
            currentActive = button;
            roomsManager.setRoom(roomIndex);
        }
    }

}
