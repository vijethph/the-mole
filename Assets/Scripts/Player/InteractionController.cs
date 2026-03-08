using System.Collections;
using System.Collections.Generic;
using FalseAlarm.Interfaces;
using UnityEngine;

namespace FalseAlarm.Player
{
    public class InteractionController : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float interactionRadius = 1.5f;
        [SerializeField] private LayerMask interactableLayer;

        [Header("UI")]
        [SerializeField] private UnityEngine.UI.Text promptLabel; // replace with TMP_Text if using TextMeshPro

        private IInteractable _currentTarget;
        private ThiefController _thief;

        private void Start()
        {
            _thief = GetComponent<ThiefController>();
        }

        private void Update()
        {
            ScanForInteractables();
            UpdatePromptLabel();

            if (Input.GetKeyDown(KeyCode.E) && _currentTarget is not null)
            {
                _currentTarget.Interact(_thief);
            }
        }

        private void ScanForInteractables()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position, interactionRadius, interactableLayer);

            _currentTarget = null;
            float closestDist = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                IInteractable interactable = hit.GetComponent<IInteractable>();
                if (interactable is null) continue;

                float dist = Vector2.Distance(transform.position, hit.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    _currentTarget = interactable;
                }
            }
        }

        private void UpdatePromptLabel()
        {
            if (promptLabel is null) return;
            promptLabel.text = _currentTarget is not null ? _currentTarget.GetInteractionPrompt() : string.Empty;
        }

        /// <summary>Returns the prompt string for external HUD consumers.</summary>
        public string GetCurrentPrompt() =>
            _currentTarget is not null ? _currentTarget.GetInteractionPrompt() : string.Empty;

        private void OnDrawGizmosSelected()
        {
            // Visualizes the interaction radius in the Scene view — Editor only
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}