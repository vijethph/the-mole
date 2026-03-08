using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Interfaces;
using FalseAlarm.Player;

// Toggles open/closed state when the Thief interacts with it.
// The physics collider is disabled when open so the Thief can pass through.
// Locked doors do not respond to interaction; unlocking is a future mole action.
namespace FalseAlarm.Interactables
{
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool isLocked;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite closedSprite;

        private BoxCollider2D _physicsCollider;   // blocks movement when door is closed
        private SpriteRenderer _spriteRenderer;
        private bool _isOpen;

        private void Awake()
        {
            // Pick the first non-trigger BoxCollider2D as the physics blocker
            foreach (BoxCollider2D col in GetComponents<BoxCollider2D>())
            {
                if (!col.isTrigger)
                {
                    _physicsCollider = col;
                    break;
                }
            }
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (isLocked) return;

            _isOpen = !_isOpen;
            _physicsCollider.enabled = !_isOpen;  // disable collision when open

            if (_spriteRenderer is not null)
                _spriteRenderer.sprite = _isOpen ? openSprite : closedSprite;
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() =>
            isLocked ? "Locked" : (_isOpen ? "Close Door" : "Open Door");
    }
}