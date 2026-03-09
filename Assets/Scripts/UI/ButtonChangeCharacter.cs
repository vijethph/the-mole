using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace FalseAlarm.UI
{
    public class ButtonChangeCharacter : MonoBehaviour
    {
        public UnityEvent changeCharacter;
        Image image;
        // Start is called before the first frame update
        void Start()
        {
            image = GetComponentInChildren<Image>();
            image.color = Color.red;
        }

        public void change()
        {
            if (image.color == Color.red)
                image.color = Color.green;
            else
                image.color = Color.red;

            changeCharacter.Invoke();
        }
    }
}