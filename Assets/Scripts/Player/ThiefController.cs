using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Managers;
using Cinemachine;
// Handles top-down movement (walk + sprint) and enables/disables player input.

namespace FalseAlarm.Player
{
    /// <summary>Tracks the Thief's current high-level state.</summary>
    public enum ThiefState { Normal, Caught, KnockoutWindow }

    public class ThiefController : BasePlayer
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintMultiplier = 1.5f;

        [SerializeField] private CinemachineVirtualCamera thiefCamera;

        private Rigidbody2D _rb;
        private Vector2 _inputDirection;

        /// <summary>True when the Thief has non-zero input this frame.</summary>
        public bool IsMoving => _inputDirection != Vector2.zero;

        protected override void Awake()
        {
            intesityOfGlobal = 1f;
            base.Awake();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            // Read raw input every frame (Update) so no keypress is ever missed.
            // GetAxisRaw gives exactly -1, 0, or +1 — no smoothing — for crisp top-down feel.
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            _inputDirection = new Vector2(h, v).normalized; // normalized prevents faster diagonal movement
            if (enabled)
                RotateTowardsMouse();

        }
        void RotateTowardsMouse()
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;

            Vector2 direction = (mouseWorld - transform.position);
            transform.up = direction;
        }
        public override void setUp()
        {
            base.setUp();
            thiefCamera.Priority = 20;
            SetInputEnabled(true);
            Debug.Log("Entering Thief Setup");
        }

        public override void block()
        {
            base.block();
            thiefCamera.Priority = 0;
            SetInputEnabled(false);
        }

        private void FixedUpdate()
        {
            // Apply velocity in FixedUpdate for consistent, frame-rate-independent physics.
            float speed = Input.GetKey(KeyCode.LeftShift) ? moveSpeed * sprintMultiplier : moveSpeed;
            _rb.velocity = _inputDirection * speed;
        }

        /// <summary>
        /// Stops all movement and freezes input.
        /// Called by PlayerControlManager when switching to the Mole.
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            if (!enabled)
            {
                _inputDirection = Vector2.zero;
                _rb.velocity = Vector2.zero;
            }

            this.enabled = enabled;
        }

        public ThiefState CurrentState { get; private set; } = ThiefState.Normal;

        /// <summary>Called by guards/cameras when the Thief is detected.</summary>
        public void OnCaught()
        {
            if (CurrentState != ThiefState.Normal) return;
            CurrentState = ThiefState.Caught;
            SetInputEnabled(false);
            GameManager.Instance.OnThiefCaught(transform.position);
        }

        /// <summary>
        /// Opens the knockout escape window.
        /// Called by future GameManager logic when dark-room conditions are met.
        /// </summary>
        public void EnterKnockoutWindow()
        {
            CurrentState = ThiefState.KnockoutWindow;
            SetInputEnabled(true);
        }

        /// <summary>Resets to Normal state — called on floor restart.</summary>
        public void ResetState()
        {
            CurrentState = ThiefState.Normal;
            SetInputEnabled(true);
        }
    }
}