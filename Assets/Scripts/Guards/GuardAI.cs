using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FalseAlarm.Managers;
using FalseAlarm.Player;

namespace FalseAlarm.Guards
{
    /// <summary>
    /// Four-state patrol AI: Patrolling -> Idle -> Investigating -> Returning.
    /// Uses direct Rigidbody2D velocity — no NavMesh required.
    /// </summary>
    public class GuardAI : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float waypointThreshold = 0.2f;
        [SerializeField] private float idleJitterMin = 0f;
        [SerializeField] private float idleJitterMax = 2f;
        [SerializeField] private float minimumFacingSpeed = 0.05f;
        [SerializeField] private float patrolStuckDistanceThreshold = 0.35f;
        [SerializeField] private float patrolStuckTimeout = 0.75f;

        [Header("Detection")]
        [SerializeField] private float visionRange = 8f;
        [SerializeField] private float visionAngle = 90f;
        [SerializeField] private LayerMask playerLayer;   // assign "Player" layer in Inspector
        [SerializeField] private LayerMask obstacleLayer; // assign "Walls" layer in Inspector

        [Header("Investigation")]
        [SerializeField] private float investigateDuration = 10f;

        [Header("Wall Avoidance")]
        [SerializeField] private float steerRayLength = 1.2f;
        [SerializeField] private float steerRayAngle = 45f;
        [SerializeField] private float steerForce = 2.5f;
        [SerializeField] private float obstacleSlideForce = 1.2f;

        private enum State { Patrolling, Idle, Investigating, Returning, AlarmResponse, ChaseThief }
        private State _state = State.Patrolling;

        private int _waypointIndex;
        private Vector2 _investigateTarget;
        private float _investigateTimer;
        private Vector2 _alarmTarget;
        private float _alarmSearchTimer;
        private Vector2 _chaseTarget;
        private float _patrolStuckTimer;

        private Rigidbody2D _rb;
        private float _baseMoveSpeed;

        // FOV cone renderer (child named "FOVCone")
        private SpriteRenderer _fovRenderer;

        // Colour palette for the FOV cone — easily tweak alpha/hue from one place.
        private static readonly Color FovColorPatrol = new Color(1.00f, 0.90f, 0.00f, 0.31f); // yellow
        private static readonly Color FovColorInvestigate = new Color(1.00f, 0.55f, 0.00f, 0.47f); // orange
        private static readonly Color FovColorDetected = new Color(1.00f, 0.12f, 0.12f, 0.71f); // red


        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _baseMoveSpeed = moveSpeed;

            // Cache the FOVCone SpriteRenderer from the child named "FOVCone".
            // Using Find on a known child name is safe in Awake (child already exists on the prefab).
            Transform fovTransform = transform.Find("FOVCone");
            if (fovTransform is not null)
                _fovRenderer = fovTransform.GetComponent<SpriteRenderer>();

            SetFovColour(FovColorPatrol);
        }

        private void FixedUpdate()
        {
            // Detection runs every physics frame regardless of movement state.
            CheckForThief();

            switch (_state)
            {
                case State.Patrolling: Patrol(); break;
                case State.Idle: /* waiting */ break;
                case State.Investigating: Investigate(); break;
                case State.Returning: ReturnToPath(); break;
                case State.AlarmResponse: AlarmResponseBehavior(); break;
                case State.ChaseThief: ChaseThiefBehavior(); break;
            }
        }

        private void Patrol()
        {
            if (waypoints is null || waypoints.Length == 0) return;

            Vector2 target = waypoints[_waypointIndex].position;
            float distanceToTarget = Vector2.Distance(transform.position, target);

            if (distanceToTarget < waypointThreshold)
            {
                _rb.velocity = Vector2.zero;
                _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
                _patrolStuckTimer = 0f;
                StartCoroutine(IdlePause());
                return;
            }

            Vector2 direction = (target - (Vector2)transform.position).normalized;
            direction = ApplyWallAvoidance(direction);

            _rb.velocity = direction * moveSpeed;
            FaceByVelocity();

            if (distanceToTarget > patrolStuckDistanceThreshold &&
                _rb.velocity.sqrMagnitude < (minimumFacingSpeed * minimumFacingSpeed))
            {
                _patrolStuckTimer += Time.fixedDeltaTime;

                if (_patrolStuckTimer >= patrolStuckTimeout)
                {
                    _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
                    _patrolStuckTimer = 0f;
                    _rb.velocity = Vector2.zero;
                }
            }
            else
            {
                _patrolStuckTimer = 0f;
            }
        }

        private IEnumerator IdlePause()
        {
            _state = State.Idle;
            _patrolStuckTimer = 0f;
            yield return new WaitForSeconds(Random.Range(idleJitterMin, idleJitterMax));
            _state = State.Patrolling;
        }

        private void Investigate()
        {
            Vector2 direction = (_investigateTarget - (Vector2)transform.position).normalized;
            direction = ApplyWallAvoidance(direction);
            _rb.velocity = direction * moveSpeed;
            FaceByVelocity();

            if (Vector2.Distance(transform.position, _investigateTarget) < waypointThreshold)
            {
                _rb.velocity = Vector2.zero;
                _investigateTimer -= Time.fixedDeltaTime;

                if (_investigateTimer <= 0f)
                    _state = State.Returning;
            }
        }

        /// <summary>
        /// Sends the guard to investigate a world-space position.
        /// Called by MoleController when the mole issues an "Order Guard" command.
        /// </summary>
        public void OrderInvestigate(Vector2 targetPosition)
        {
            _investigateTarget = targetPosition;
            _investigateTimer = investigateDuration;
            _patrolStuckTimer = 0f;
            _state = State.Investigating;
            SetFovColour(FovColorInvestigate); // orange cone while investigating
        }

        // <summary>
        /// Called by AlarmManager when an alarm is raised.
        /// Guard sprints to <paramref name="alarmPosition"/> and searches for
        /// <paramref name="searchDuration"/> seconds before resuming patrol.
        /// </summary>
        public void RespondToAlarm(Vector2 alarmPosition, float searchDuration)
        {
            _alarmTarget = alarmPosition;
            _alarmSearchTimer = searchDuration;
            _patrolStuckTimer = 0f;
            _state = State.AlarmResponse;
            SetFovColour(FovColorDetected); // red cone during alarm response
        }

        private void AlarmResponseBehavior()
        {
            float distToTarget = Vector2.Distance(transform.position, _alarmTarget);

            if (distToTarget > waypointThreshold)
            {
                // Sprint to alarm source.
                Vector2 direction = (_alarmTarget - (Vector2)transform.position).normalized;
                direction = ApplyWallAvoidance(direction);
                _rb.velocity = direction * (moveSpeed * 1.5f); // sprint speed
                FaceByVelocity();

                if (_rb.velocity.sqrMagnitude < (minimumFacingSpeed * minimumFacingSpeed))
                {
                    _alarmSearchTimer -= Time.fixedDeltaTime;
                    if (_alarmSearchTimer <= 0f)
                    {
                        _state = State.Returning;
                        SetFovColour(FovColorPatrol);
                    }
                }
            }
            else
            {
                // Arrived — search in place for searchDuration.
                _rb.velocity = Vector2.zero;
                _alarmSearchTimer -= Time.fixedDeltaTime;

                if (_alarmSearchTimer <= 0f)
                {
                    // Search done — resume patrol from nearest waypoint.
                    _state = State.Returning;
                    SetFovColour(FovColorPatrol);
                }
            }
        }

        private void ReturnToPath()
        {
            _waypointIndex = FindNearestWaypoint();
            _patrolStuckTimer = 0f;
            _state = State.Patrolling;
            SetFovColour(FovColorPatrol); // back to yellow on resuming patrol
        }

        /// <summary>
        /// Called by GameManager when the thief is detected.
        /// Guard sprints to the thief's last known position.
        /// </summary>
        public void StartChasingThief(Vector2 thiefPosition)
        {
            _chaseTarget = thiefPosition;
            _patrolStuckTimer = 0f;
            _state = State.ChaseThief;
            SetFovColour(FovColorDetected);
        }

        private void ChaseThiefBehavior()
        {
            float distToTarget = Vector2.Distance(transform.position, _chaseTarget);

            if (distToTarget > waypointThreshold)
            {
                Vector2 direction = (_chaseTarget - (Vector2)transform.position).normalized;
                direction = ApplyWallAvoidance(direction);
                _rb.velocity = direction * (moveSpeed * 1.5f);
                FaceByVelocity();
                return;
            }

            _rb.velocity = Vector2.zero;
        }

        private Vector2 ApplyWallAvoidance(Vector2 desiredDirection)
        {
            if (desiredDirection == Vector2.zero)
                return desiredDirection;

            Vector2 origin = _rb.position;
            Vector2 steer = desiredDirection;
            float[] angles = { 0f, steerRayAngle, -steerRayAngle, steerRayAngle * 0.5f, -steerRayAngle * 0.5f };
            bool frontBlocked = false;
            Vector2 frontNormal = Vector2.zero;

            foreach (float angle in angles)
            {
                Vector2 rayDirection = Quaternion.Euler(0f, 0f, angle) * desiredDirection;
                RaycastHit2D hit = Physics2D.Raycast(origin, rayDirection, steerRayLength, obstacleLayer);

                if (hit.collider is null)
                    continue;

                if (Mathf.Abs(angle) < 0.001f)
                {
                    frontBlocked = true;
                    frontNormal = hit.normal;
                }

                float proximity = 1f - (hit.distance / Mathf.Max(steerRayLength, 0.01f));
                steer += hit.normal * (proximity * steerForce);
            }

            if (frontBlocked)
            {
                Vector2 tangentA = Vector2.Perpendicular(frontNormal).normalized;
                Vector2 tangentB = -tangentA;
                Vector2 chosenTangent = Vector2.Dot(tangentA, desiredDirection) >= Vector2.Dot(tangentB, desiredDirection)
                    ? tangentA
                    : tangentB;
                steer += chosenTangent * obstacleSlideForce;
            }

            return steer.normalized;
        }

        private int FindNearestWaypoint()
        {
            int nearest = 0;
            float minDist = float.MaxValue;

            for (int i = 0; i < waypoints.Length; i++)
            {
                float dist = Vector2.Distance(transform.position, waypoints[i].position);
                if (dist < minDist) { minDist = dist; nearest = i; }
            }

            return nearest;
        }

        private void CheckForThief()
        {
            // 1. Broad-phase: find all colliders in vision radius on the Player layer.
            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position, visionRange, playerLayer);

            foreach (Collider2D hit in hits)
            {
                if (!hit.CompareTag("Thief")) continue;

                // 2. Angle check: is the thief inside the guard's forward cone?
                Vector2 dirToThief = (hit.transform.position - transform.position).normalized;
                float angleToThief = Vector2.Angle(transform.up, dirToThief);

                if (angleToThief > visionAngle / 2f) continue;

                // 3. Line-of-sight: raycast against Walls layer.
                //    A wall hit before reaching the thief blocks vision.
                RaycastHit2D ray = Physics2D.Raycast(
                    transform.position, dirToThief, visionRange, obstacleLayer);

                bool clear = ray.collider is null || ray.collider.CompareTag("Thief");

                if (clear)
                    OnThiefDetected(hit.GetComponent<ThiefController>());
            }
        }

        private void OnThiefDetected(ThiefController thief)
        {
            if (thief is null) return;
            SetFovColour(FovColorDetected);
            thief.OnCaught(); // floor restart only — no alarm raised
        }

        /// <summary>
        /// Sets the FOV cone tint colour. No-ops safely if the child is missing.
        /// </summary>
        private void SetFovColour(Color colour)
        {
            if (_fovRenderer is not null)
                _fovRenderer.color = colour;
        }

        /// <summary>Rotates the guard sprite to face its movement direction.</summary>
        private void FaceDirection(Vector2 direction)
        {
            if (direction == Vector2.zero) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void FaceByVelocity()
        {
            if (_rb.velocity.sqrMagnitude < (minimumFacingSpeed * minimumFacingSpeed))
                return;

            FaceDirection(_rb.velocity.normalized);
        }

        /// <summary>Draws vision radius and forward-cone edges in the Scene view (editor only).</summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, visionRange);

            float halfAngle = visionAngle / 2f;
            Vector3 leftEdge = Quaternion.Euler(0f, 0f, halfAngle) * transform.up * visionRange;
            Vector3 rightEdge = Quaternion.Euler(0f, 0f, -halfAngle) * transform.up * visionRange;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, transform.position + leftEdge);
            Gizmos.DrawLine(transform.position, transform.position + rightEdge);
        }
    }
}