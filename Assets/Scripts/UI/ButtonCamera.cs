using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.UI;

namespace TheMole.UI
{
    public class ButtonCamera : MonoBehaviour
    {
        public int IndexOfRoom;
        public Button button;
        private Image image;

        void Awake()
        {
            image = GetComponent<Image>();
            button = GetComponent<Button>();
        }

        public void turnOnColor()
        {
            image.color = Color.green;
        }

        public void turnOffColor()
        {
            image.color = Color.white;
        }
    }
}