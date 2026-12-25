using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheMole.Interfaces;
using TheMole.Managers;
using TheMole.Player;

// Single-use interaction — once opened, further interaction is ignored.
// Opening the safe is the per-floor win precondition; the Thief must then reach the Exit.

namespace TheMole.Interactables
{
    public class Safe : MonoBehaviour, IInteractable
    {
        [SerializeField] private Sprite openSprite;
        [SerializeField] private AudioClip latchClip;
        [SerializeField] private AudioClip coinsClip;

        private bool _isOpened;
        private SpriteRenderer _spriteRenderer;
        private AudioSource _audio;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _audio = GetComponent<AudioSource>();
            if (_audio is null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0.6f;
            }
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (_isOpened) return;

            _isOpened = true;

            if (_spriteRenderer is not null && openSprite is not null)
                _spriteRenderer.sprite = openSprite;

            if (_audio is not null)
            {
                if (latchClip is not null) _audio.PlayOneShot(latchClip);
                if (coinsClip is not null) _audio.PlayOneShot(coinsClip, 0.8f);
            }

            GameManager.Instance.OnSafeOpened();
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() => _isOpened ? string.Empty : "Crack Safe";
    }
}