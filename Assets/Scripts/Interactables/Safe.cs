using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Interfaces;
using FalseAlarm.Managers;
using FalseAlarm.Player;

// Single-use interaction — once opened, further interaction is ignored.
// Opening the safe is the per-floor win precondition; the Thief must then reach the Exit.

namespace FalseAlarm.Interactables
{
    public class Safe : MonoBehaviour, IInteractable
    {
        [SerializeField] private Sprite openSprite;

        private bool _isOpened;
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (_isOpened) return;

            _isOpened = true;

            if (_spriteRenderer is not null && openSprite is not null)
                _spriteRenderer.sprite = openSprite;

            GameManager.Instance.OnSafeOpened();
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() => _isOpened ? string.Empty : "Crack Safe";
    }
}