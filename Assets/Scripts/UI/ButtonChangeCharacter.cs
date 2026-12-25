using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TheMole.Managers;
using TheMole.Player;

namespace TheMole.UI
{
    /// <summary>
    /// The "Change" button: clicking switches the active character, and the
    /// button's child image+text show WHICH character is active (labeled
    /// indicator — replaces the old unlabeled red/green square).
    /// </summary>
    public class ButtonChangeCharacter : MonoBehaviour
    {
        public UnityEvent changeCharacter;
        [SerializeField] private PlayerManager playerManager;

        private Image statusImage;
        private TMPro.TextMeshProUGUI statusLabel;

        private static readonly Color ThiefActive = new Color(0.95f, 0.62f, 0.10f); // amber
        private static readonly Color MoleActive = new Color(0.25f, 0.85f, 0.35f);   // green

        private void Awake()
        {
            if (playerManager is null)
                playerManager = FindAnyObjectByType<PlayerManager>();
        }

        void Start()
        {
            statusImage = GetComponentInChildren<Image>();
            statusLabel = GetComponentInChildren<TMPro.TextMeshProUGUI>();

            Button button = GetComponent<Button>();
            if (button is not null && button.onClick.GetPersistentEventCount() == 0)
                button.onClick.AddListener(change);

            if (playerManager is not null)
                playerManager.OnActiveChanged += UpdateIndicator;
            else
                Debug.LogWarning("[ButtonChangeCharacter] PlayerManager not found at Start.");

            UpdateIndicator(playerManager != null ? playerManager.ActiveCharacter : null);
        }

        private void OnDestroy()
        {
            if (playerManager is not null)
                playerManager.OnActiveChanged -= UpdateIndicator;
        }

        public void change()
        {
            AudioManager.Instance?.playSFX("ActivateButton");

            if (playerManager is null)
                playerManager = FindAnyObjectByType<PlayerManager>();

            if (playerManager is not null)
                playerManager.changeCharacter();
            else
                Debug.LogWarning("[ButtonChangeCharacter] PlayerManager not found — character switch skipped.");

            // Fire any additional listeners wired in the Inspector.
            changeCharacter?.Invoke();
        }

        /// <summary>Shows which character is active: labeled chip, not a bare colour square.</summary>
        private void UpdateIndicator(BasePlayer active)
        {
            bool thiefActive = active is ThiefController;

            if (statusImage is not null)
                statusImage.color = thiefActive ? ThiefActive : MoleActive;

            if (statusLabel is not null)
            {
                statusLabel.text = thiefActive ? "THIEF" : "MOLE";
                statusLabel.color = Color.white;
            }
        }
    }
}
