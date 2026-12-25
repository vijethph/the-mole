using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheMole.Interfaces;
using TheMole.Player;

// Toggles open/closed state when the Thief interacts with it.
// The physics collider is disabled when open so the Thief can pass through.
// Locked doors do not respond to interaction; unlocking is a future mole action.
namespace TheMole.Interactables
{
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool isLocked;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private BoxCollider2D _physicsCollider;   // blocks movement when door is closed
        private SpriteRenderer _spriteRenderer;
        private AudioSource _audio;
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
            _audio = GetComponent<AudioSource>();
            if (_audio is null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0.6f;
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip is not null && _audio is not null)
                _audio.PlayOneShot(clip);
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (isLocked) return;

            _isOpen = !_isOpen;
            _physicsCollider.enabled = !_isOpen;  // disable collision when open
            PlayClip(_isOpen ? openClip : closeClip);

            if (_spriteRenderer is not null)
                _spriteRenderer.sprite = _isOpen ? openSprite : closedSprite;
        }

        /// <summary>
        /// Opens the door for a guard (NavMesh pathing crosses doorways).
        /// Locked doors refuse, matching <see cref="Interact"/>.
        /// </summary>
        public void OpenForGuard()
        {
            if (isLocked || _isOpen) return;
            _isOpen = true;
            if (_physicsCollider is not null) _physicsCollider.enabled = false;
            if (_spriteRenderer is not null && openSprite is not null)
                _spriteRenderer.sprite = openSprite;
            PlayClip(openClip);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Guard"))
                OpenForGuard();
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() =>
            isLocked ? "Locked" : (_isOpen ? "Close Door" : "Open Door");
    }
}