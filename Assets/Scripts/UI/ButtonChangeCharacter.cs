using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using FalseAlarm.Managers;

namespace FalseAlarm.UI
{
    public class ButtonChangeCharacter : MonoBehaviour
    {
        public UnityEvent changeCharacter;
        [SerializeField] private PlayerManager playerManager;

        private Image image;
        private bool _isInvokingChange;

        private void Awake()
        {
            if (playerManager is null)
                playerManager = FindAnyObjectByType<PlayerManager>();
        }

        // Start is called before the first frame update
        void Start()
        {
            image = GetComponentInChildren<Image>();
            if (image is not null)
                image.color = Color.red;

            Button button = GetComponent<Button>();
            if (button is not null && button.onClick.GetPersistentEventCount() == 0)
            {
                button.onClick.AddListener(change);
                Debug.Log("[ButtonChangeCharacter] Auto-wired Button.onClick -> change().");
            }

            if (playerManager is null)
                Debug.LogWarning("[ButtonChangeCharacter] PlayerManager not found at Start.");
        }

        public void change()
        {
            if (_isInvokingChange)
                return;

            _isInvokingChange = true;
            try
            {
                AudioManager.Instance.playSFX("ActivateButton");
                Debug.Log("[ButtonChangeCharacter] Change button clicked.");

                if (image is not null)
                {
                    image.color = image.color == Color.red ? Color.green : Color.red;
                    Debug.Log($"[ButtonChangeCharacter] Button colour is now {image.color}.");
                }

                // Always switch via PlayerManager — this is the authoritative path.
                // The UnityEvent (changeCharacter) is preserved for additional scene-specific
                // listeners but must never be the sole entry point for the switch.
                if (playerManager is null)
                    playerManager = FindAnyObjectByType<PlayerManager>();

                if (playerManager is not null)
                {
                    Debug.Log($"[ButtonChangeCharacter] Calling PlayerManager.changeCharacter().");
                    playerManager.changeCharacter();
                }
                else
                {
                    Debug.LogWarning("[ButtonChangeCharacter] PlayerManager not found — character switch skipped.");
                }

                // Fire any additional listeners wired in the Inspector.
                changeCharacter?.Invoke();
            }
            finally
            {
                _isInvokingChange = false;
            }
        }
    }
}