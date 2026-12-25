using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TheMole.Managers;

namespace TheMole.Miscellaneous
{
    public class CameraInRoom : MonoBehaviour
    {
        Light2D freeform;

        [SerializeField] private float size = 5;
        [SerializeField] private float coneAngle = 45f;

        [Header("Sweep Rotation")]
        [SerializeField] private float sweepSpeed = 30f;        // degrees per second
        [SerializeField] private float sweepMinAngle = -60f;    // left limit in local Z degrees
        [SerializeField] private float sweepMaxAngle = 60f;    // right limit in local Z degrees

        private float _baseAngle;
        private float _currentAngle = 0f;
        private bool _sweepingRight = true;

        [Header("Malfunction")]
        [SerializeField] public bool IsMalfunctioning;

        private bool _isDisabled;

        [Header("Detection")]
        [SerializeField] private float detectionRange = 10f;
        [SerializeField] private LayerMask playerLayer;   // assign "Player" layer
        [SerializeField] private LayerMask obstacleLayer; // assign "Walls" layer (cameras ignore partitions)

        private FovMeshRenderer _fovMesh;

        void Start()
        {
            freeform = GetComponentInChildren<Light2D>();
            _currentAngle = 0;
            _baseAngle = transform.eulerAngles.z;
            SetupConeLight();

            _fovMesh = GetComponentInChildren<FovMeshRenderer>();
            if (_fovMesh != null)
            {
                _fovMesh.Configure(size, coneAngle, obstacleLayer);
                _fovMesh.SetColour(new Color(1f, 0.95f, 0.6f, 0.22f));
            }
        }

        private void Update()
        {
            if (_isDisabled) return;
            SweepRotation();
            _fovMesh?.BuildFor(transform.position, transform.up);
            CheckForThief();
        }

        private void SweepRotation()
        {
            _currentAngle += (_sweepingRight ? 1f : -1f) * sweepSpeed * Time.deltaTime;

            if (_currentAngle >= sweepMaxAngle) { _currentAngle = sweepMaxAngle; _sweepingRight = false; }
            if (_currentAngle <= sweepMinAngle) { _currentAngle = sweepMinAngle; _sweepingRight = true; }

            float targetAngle = _baseAngle + _currentAngle;

            transform.rotation = Quaternion.Euler(0f, 0f, targetAngle);
        }

        private void CheckForThief()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, detectionRange, playerLayer);

            foreach (Collider2D hit in hits)
            {
                if (!hit.CompareTag("Thief")) continue;

                Vector2 dirToThief = (hit.transform.position - transform.position).normalized;
                float angleToThief = Vector2.Angle(transform.up, dirToThief);

                if (angleToThief > coneAngle / 2f) continue;

                // NOTE: cameras ignore partitions, so we only raycast against Walls.
                RaycastHit2D ray = Physics2D.Raycast(
                    transform.position, dirToThief, detectionRange, obstacleLayer);

                bool clear = ray.collider is null || ray.collider.CompareTag("Thief");

                if (clear)
                    OnThiefSpotted(hit.transform.position);
            }
        }

        private void OnThiefSpotted(Vector2 thiefPosition)
        {
            // SPEC RULE: cameras do NOT trigger alarms. Detection is mole-vision only.
            // Do NOT call AlarmManager here.

        }

        /// <summary>
        /// Temporarily disables this camera. Called by mole's DisableCamera action.
        /// If <see cref="IsMalfunctioning"/>, deterministically fails and charges the higher trust cost.
        /// </summary>
        public void DisableForDuration(float duration)
        {
            if (IsMalfunctioning)
            {
                GameManager.Instance.OnMalfunctionDetected("Camera");
                TrustManager.Instance.ApplyMoleActionCost(false); // -25 trust
                return;
            }

            StartCoroutine(DisableCoroutine(duration));
            TrustManager.Instance.ApplyMoleActionCost(true); // -5 trust
        }

        private System.Collections.IEnumerator DisableCoroutine(float duration)
        {
            _isDisabled = true;
            // Hide the URP light cone visually.
            var light = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            if (light is not null) light.enabled = false;
            _fovMesh?.SetVisible(false);

            yield return new WaitForSeconds(duration);

            _isDisabled = false;
            if (light is not null) light.enabled = true;
            _fovMesh?.SetVisible(true);
        }

        void SetupConeLight()
        {
            freeform.lightType = Light2D.LightType.Freeform;

            float halfAngle = coneAngle / 2f;
            float angleStep = coneAngle / 20f;
            List<Vector3> points = new List<Vector3>
        {
            Vector3.zero
        };

            for (float angle = -halfAngle; angle <= halfAngle; angle += angleStep)
            {
                float rad = Mathf.Deg2Rad * angle;
                Vector3 dir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
                dir = dir * size;
                points.Add(dir);
            }

            freeform.SetShapePath(points.ToArray());
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            float halfAngle = coneAngle / 2f;

            Vector3 origin = transform.position;
            Vector3 upDir = transform.up * size;

            Vector3 leftEdge = Quaternion.Euler(0, 0, halfAngle) * upDir;
            Vector3 rightEdge = Quaternion.Euler(0, 0, -halfAngle) * upDir;

            Gizmos.DrawRay(origin, leftEdge);
            Gizmos.DrawRay(origin, rightEdge);

            int arcSegments = 20;
            float angleStep = coneAngle / arcSegments;
            Vector3 prevPoint = origin + Quaternion.Euler(0, 0, halfAngle) * upDir;

            for (int i = 1; i <= arcSegments; i++)
            {
                float angle = halfAngle - (i * angleStep);
                Vector3 nextPoint = origin + Quaternion.Euler(0, 0, angle) * upDir;
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }
    }
}