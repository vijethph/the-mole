using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TheMole.Interactables;
using TheMole.Managers;
using TheMole.Miscellaneous;
using TheMole.Player;

namespace TheMole.Guards
{
    /// <summary>
    /// Guard AI: Patrolling -> Idle -> Investigating -> Returning, plus
    /// AlarmResponse and ChaseThief. Movement is NavMesh-based (NavMeshPlus
    /// 2D surfaces) — agents path around walls globally instead of steering
    /// locally. Detection fills a suspicion meter before catching the thief.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float waypointThreshold = 0.2f;
        [SerializeField] private float idleJitterMin = 0f;
        [SerializeField] private float idleJitterMax = 2f;
        [SerializeField] private float minimumFacingSpeed = 0.05f;

        [Header("Detection")]
        [SerializeField] private float visionRange = 8f;
        [SerializeField] private float visionAngle = 90f;
        [SerializeField] private LayerMask playerLayer;   // assign "Player" layer in Inspector
        [SerializeField] private LayerMask obstacleLayer; // assign "Walls" layer in Inspector
        [SerializeField] private float suspicionFillTime = 1.2f;
        [SerializeField] private float suspicionDecayRate = 0.5f;

        [Header("Investigation")]
        [SerializeField] private float investigateDuration = 10f;

        private enum State { Patrolling, Idle, Investigating, Returning, AlarmResponse, ChaseThief }
        private State _state = State.Patrolling;

        private int _waypointIndex;
        private Vector2 _investigateTarget;
        private float _investigateTimer;
        private Vector2 _alarmTarget;
        private float _alarmSearchTimer;
        private int _alarmPhase; // 0 = traveling to alarm, 1 = sweeping
        private readonly List<Vector2> _sweepPoints = new();
        private int _sweepIndex;
        private bool _alarmNotified;
        private Vector2 _chaseTarget;
        private float _chaseRetargetTimer;

        private NavMeshAgent _agent;
        private SuspicionMeter _suspicion;
        private readonly Collider2D[] _visionBuffer = new Collider2D[8];
        private readonly Collider2D[] _doorBuffer = new Collider2D[8];
        private float _doorCheckTimer;
        private bool _canSeeThief;
        private ThiefController _seenThief;
        private Vector2 _lastKnownThiefPos;

        private bool _hasDestination;
        private Vector2 _currentDestination;
        private float _invalidPathTime;
        private float _stuckTime;

        // FOV cone (child named "FOVCone"): raycast mesh if present, else sprite tint.
        private SpriteRenderer _fovRenderer;
        private FovMeshRenderer _fovMesh;

        // Colour palette for the FOV cone — easily tweak alpha/hue from one place.
        private static readonly Color FovColorPatrol = new Color(1.00f, 0.90f, 0.00f, 0.31f); // yellow
        private static readonly Color FovColorInvestigate = new Color(1.00f, 0.55f, 0.00f, 0.47f); // orange
        private static readonly Color FovColorDetected = new Color(1.00f, 0.12f, 0.12f, 0.71f); // red

        // NavMeshAgent on Unity 2022.3 sticks when moving exactly along +Y (x == 0);
        // nudge destinations off the axis (NavMeshPlus wiki workaround).
        private const float AgentDrift = 0.0001f;

        /// <summary>Current suspicion fill 0..1 (exposed for verification tooling).</summary>
        public float SuspicionValue => _suspicion?.Value ?? 0f;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            // NavMeshAgent would rotate the object off the 2D plane; we face sprites ourselves.
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _suspicion = new SuspicionMeter(suspicionFillTime, suspicionDecayRate);

            // Cache the FOVCone child ("FOVCone"): prefer the raycast-clipped mesh renderer.
            Transform fovTransform = transform.Find("FOVCone");
            if (fovTransform is not null)
            {
                _fovMesh = fovTransform.GetComponent<FovMeshRenderer>();
                if (_fovMesh is not null)
                    _fovMesh.Configure(visionRange, visionAngle, obstacleLayer);
                else
                    _fovRenderer = fovTransform.GetComponent<SpriteRenderer>();
            }

            SetFovColour(FovColorPatrol);
        }

        private void OnDisable()
        {
            // E.g. knockout disables this component — a NavMeshAgent is a separate
            // component that would otherwise keep walking the guard's corpse along.
            if (_agent != null)
                _agent.isStopped = true;

            // If we were dispatched to an alarm, report completion so the alarm
            // can reset instead of waiting for the watchdog.
            if (_state == State.AlarmResponse && !_alarmNotified && AlarmManager.Instance != null)
            {
                _alarmNotified = true;
                AlarmManager.Instance.NotifyGuardSearchComplete(this);
            }
        }

        private void FixedUpdate()
        {
            CheckForThief();
            _suspicion.Tick(Time.fixedDeltaTime, _canSeeThief);

            if (_suspicion.CrossedInvestigateThreshold && _state != State.AlarmResponse && _state != State.ChaseThief)
                OrderInvestigate(_lastKnownThiefPos);

            if (_suspicion.IsFull && _seenThief is not null)
            {
                OnThiefDetected(_seenThief);
                _suspicion.Reset();
            }

            UpdateFovColour();
            _fovMesh?.BuildFor(transform.position, transform.up);
            TryOpenNearbyDoors();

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
            DriveTo(target, moveSpeed);
            FaceByVelocity();

            if (HasArrived(target))
            {
                StopAgent();
                _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
                StartCoroutine(IdlePause());
            }
        }

        private IEnumerator IdlePause()
        {
            _state = State.Idle;
            yield return new WaitForSeconds(Random.Range(idleJitterMin, idleJitterMax));
            // An alarm/investigate may have diverted the guard meanwhile — don't stomp it.
            if (_state == State.Idle)
                _state = State.Patrolling;
        }

        private void Investigate()
        {
            DriveTo(_investigateTarget, moveSpeed);
            FaceByVelocity();

            if (HasArrived(_investigateTarget))
            {
                StopAgent();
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
            // An alarm response or active chase takes precedence; the mole's order
            // is dropped rather than stomping the guard mid-response (which would
            // strand its alarm completion report).
            if (_state == State.AlarmResponse || _state == State.ChaseThief) return;
            _investigateTarget = targetPosition;
            _investigateTimer = investigateDuration;
            _hasDestination = false;
            _state = State.Investigating;
        }

        /// <summary>
        /// Called by AlarmManager when an alarm is raised.
        /// Guard sprints to the nearest active alarm and sweeps the area for
        /// <paramref name="searchDuration"/> seconds before resuming patrol.
        /// </summary>
        public void RespondToAlarm(Vector2 alarmPosition, float searchDuration)
        {
            _alarmTarget = NearestActiveAlarm(alarmPosition);
            _alarmSearchTimer = searchDuration;
            _alarmPhase = 0;
            _sweepPoints.Clear();
            _sweepIndex = 0;
            _alarmNotified = false;
            _hasDestination = false;
            _state = State.AlarmResponse;
        }

        private Vector2 NearestActiveAlarm(Vector2 fallback)
        {
            if (AlarmManager.Instance is null) return fallback;
            Vector2 best = fallback;
            float bestDist = float.MaxValue;
            foreach (Vector2 pos in AlarmManager.Instance.ActiveAlarmPositions)
            {
                float d = Vector2.Distance(transform.position, pos);
                if (d < bestDist) { bestDist = d; best = pos; }
            }
            return best;
        }

        private void AlarmResponseBehavior()
        {
            if (_alarmPhase == 0)
            {
                DriveTo(_alarmTarget, moveSpeed * 1.5f); // sprint
                FaceByVelocity();
                if (HasArrived(_alarmTarget))
                {
                    _alarmPhase = 1;
                    BuildSweepPoints(_alarmTarget);
                    _hasDestination = false;
                }
                return;
            }

            // Sweeping: spend the search budget visiting sample points around the source.
            _alarmSearchTimer -= Time.fixedDeltaTime;
            if (_alarmSearchTimer <= 0f)
            {
                FinishAlarmResponse();
                return;
            }

            if (_sweepIndex < _sweepPoints.Count)
            {
                Vector2 point = _sweepPoints[_sweepIndex];
                DriveTo(point, moveSpeed * 1.2f);
                FaceByVelocity();
                if (HasArrived(point))
                {
                    _sweepIndex++;
                    _hasDestination = false;
                }
            }
            else
            {
                StopAgent();
            }
        }

        private void BuildSweepPoints(Vector2 center)
        {
            _sweepPoints.Clear();
            for (int i = 0; i < 3; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(1.5f, 3.5f);
                Vector3 candidate = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    _sweepPoints.Add(hit.position);
                if (_sweepPoints.Count >= 2 && i == 2) break;
            }
            _sweepIndex = 0;
        }

        private void FinishAlarmResponse()
        {
            StopAgent();
            if (!_alarmNotified)
            {
                _alarmNotified = true;
                AlarmManager.Instance?.NotifyGuardSearchComplete(this);
            }
            _state = State.Returning;
        }

        private void ReturnToPath()
        {
            _waypointIndex = FindNearestWaypoint();
            _hasDestination = false;
            _state = State.Patrolling;
        }

        /// <summary>
        /// Called by GameManager when the thief is detected.
        /// Guard sprints to the thief, re-targeting while visible and
        /// continuing to the last-known position when sight is lost.
        /// </summary>
        public void StartChasingThief(Vector2 thiefPosition)
        {
            _chaseTarget = thiefPosition;
            _lastKnownThiefPos = thiefPosition;
            _chaseRetargetTimer = 0f;
            _hasDestination = false;
            _state = State.ChaseThief;
        }

        private void ChaseThiefBehavior()
        {
            _chaseRetargetTimer -= Time.fixedDeltaTime;
            if (_canSeeThief)
            {
                _lastKnownThiefPos = _seenThief.transform.position;
                if (_chaseRetargetTimer <= 0f)
                {
                    _chaseTarget = _lastKnownThiefPos;
                    _hasDestination = false;
                    _chaseRetargetTimer = 0.25f;
                }
            }

            DriveTo(_chaseTarget, moveSpeed * 1.5f);
            FaceByVelocity();

            if (HasArrived(_chaseTarget) && !_canSeeThief)
                StopAgent();
        }

        // ---- NavMesh movement helpers ----

        private void DriveTo(Vector2 destination, float speed)
        {
            if (_agent is null) return;

            if (!_agent.isOnNavMesh &&
                NavMesh.SamplePosition(transform.position, out NavMeshHit selfHit, 2f, NavMesh.AllAreas))
                _agent.Warp(selfHit.position);

            _agent.isStopped = false;
            _agent.speed = speed;

            Vector3 target = destination;
            if (Mathf.Abs(transform.position.x - target.x) < AgentDrift)
                target += new Vector3(AgentDrift, 0f, 0f);

            if (!_hasDestination || Vector2.Distance(_currentDestination, target) > 0.4f)
            {
                // Snap to the mesh so off-mesh destinations (e.g. alarm point inside a
                // trigger) still produce a valid path instead of PathInvalid.
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    target = hit.position;
                _agent.SetDestination(target);
                _currentDestination = target;
                _hasDestination = true;
                _invalidPathTime = 0f;
            }
        }

        private bool HasArrived(Vector2 destination)
        {
            if (_agent is null)
                return Vector2.Distance(transform.position, destination) < waypointThreshold;
            if (_agent.pathPending) return false;
            if (_agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                // Transient invalid paths happen mid-repath; only give up when sustained.
                _invalidPathTime += Time.fixedDeltaTime;
                return _invalidPathTime > 1.5f;
            }
            _invalidPathTime = 0f;

            // Physically blocked (locked door panel, sealed doorway): path is still
            // PathComplete but the agent makes no progress. Treat sustained stall
            // as arrival so states advance instead of grinding forever.
            if (_agent.remainingDistance > 1f && _agent.velocity.magnitude < 0.05f)
            {
                _stuckTime += Time.fixedDeltaTime;
                if (_stuckTime > 2f)
                {
                    _stuckTime = 0f;
                    return true;
                }
            }
            else
            {
                _stuckTime = 0f;
            }

            return _agent.remainingDistance <= _agent.stoppingDistance + 0.05f
                || Vector2.Distance(transform.position, destination) < waypointThreshold;
        }

        private void StopAgent()
        {
            if (_agent is not null) _agent.isStopped = true;
            _hasDestination = false;
        }

        private int FindNearestWaypoint()
        {
            if (waypoints is null || waypoints.Length == 0) return 0;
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
            _canSeeThief = false;
            _seenThief = null;

            // 1. Broad-phase: find colliders in vision radius on the Player layer (no alloc).
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, visionRange, _visionBuffer, playerLayer);

            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _visionBuffer[i];
                if (hit is null || !hit.CompareTag("Thief")) continue;

                // 2. Angle check: is the thief inside the guard's forward cone?
                Vector2 dirToThief = (hit.transform.position - transform.position).normalized;
                float angleToThief = Vector2.Angle(transform.up, dirToThief);

                if (angleToThief > visionAngle / 2f) continue;

                // 3. Line-of-sight: raycast against Walls layer.
                RaycastHit2D ray = Physics2D.Raycast(
                    transform.position, dirToThief, visionRange, obstacleLayer);

                bool clear = ray.collider is null || ray.collider.CompareTag("Thief");

                if (clear)
                {
                    _canSeeThief = true;
                    _seenThief = hit.GetComponent<ThiefController>();
                    _lastKnownThiefPos = hit.transform.position;
                    return;
                }
            }
        }

        /// <summary>
        /// NavMesh paths cross doorways (doors are ignored in the bake), so a guard
        /// must open doors by proximity — trigger zones alone are unreliable when
        /// the agent approaches a panel edge-on.
        /// </summary>
        private void TryOpenNearbyDoors()
        {
            _doorCheckTimer -= Time.fixedDeltaTime;
            if (_doorCheckTimer > 0f) return;
            _doorCheckTimer = 0.1f;

            int count = Physics2D.OverlapCircleNonAlloc(transform.position, 1.4f, _doorBuffer);
            for (int i = 0; i < count; i++)
            {
                var door = _doorBuffer[i]?.GetComponent<Door>();
                if (door != null) door.OpenForGuard();
            }
        }

        private void OnThiefDetected(ThiefController thief)
        {
            if (thief is null) return;
            SetFovColour(FovColorDetected);
            thief.OnCaught(); // catch-resolution flow in GameManager (knockout window) — no alarm raised
        }

        /// <summary>
        /// Sets the FOV cone tint colour. No-ops safely if the child is missing.
        /// </summary>
        private void SetFovColour(Color colour)
        {
            if (_fovMesh is not null)
                _fovMesh.SetColour(colour);
            else if (_fovRenderer is not null)
                _fovRenderer.color = colour;
        }

        private void UpdateFovColour()
        {
            Color colour = _state switch
            {
                State.AlarmResponse => FovColorDetected,
                State.ChaseThief => FovColorDetected,
                State.Investigating => FovColorInvestigate,
                _ => FovColorPatrol,
            };

            // While suspicious but not yet caught/alarming, lerp toward orange by fill level.
            if (_state == State.Patrolling || _state == State.Idle || _state == State.Returning)
                colour = Color.Lerp(FovColorPatrol, FovColorInvestigate, _suspicion.Value);

            SetFovColour(colour);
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
            if (_agent is null) return;
            Vector3 v = _agent.velocity;
            if (v.sqrMagnitude < minimumFacingSpeed * minimumFacingSpeed) return;
            FaceDirection(new Vector2(v.x, v.y));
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
