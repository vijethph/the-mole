using UnityEngine;

namespace TheMole.Miscellaneous
{
    /// <summary>
    /// Builds a triangle-fan vision cone mesh, raycast-clipped against walls so the
    /// cone never shines through geometry. One reused Mesh; rebuilds are throttled.
    /// Used by guards (FOVCone child) and security cameras.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class FovMeshRenderer : MonoBehaviour
    {
        [SerializeField] private float range = 8f;
        [SerializeField] private float angleDegrees = 90f;
        [SerializeField] private int segments = 24;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private float rebuildInterval = 0.05f;

        private Mesh _mesh;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Vector3[] _vertices;
        private float _nextRebuildTime;

        public void Configure(float newRange, float newAngleDegrees, LayerMask newObstacleLayer)
        {
            range = newRange;
            angleDegrees = newAngleDegrees;
            obstacleLayer = newObstacleLayer;
            _nextRebuildTime = 0f;
        }

        private void Awake()
        {
            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            EnsureMesh();
        }

        private void EnsureMesh()
        {
            if (_mesh != null) return;
            _mesh = new Mesh { name = "FOVConeMesh" };
            _vertices = new Vector3[segments + 2];
            var triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3 + 0] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _filter.sharedMesh = _mesh;
        }

        /// <summary>Rebuilds the fan (throttled to <see cref="rebuildInterval"/> seconds).</summary>
        public void BuildFor(Vector3 origin, Vector2 facingDirection)
        {
            if (Time.time < _nextRebuildTime) return;
            _nextRebuildTime = Time.time + rebuildInterval;
            EnsureMesh();

            float half = angleDegrees * 0.5f;
            // Vertices live in this object's local space; convert the world facing
            // direction into local space so the fan centre aligns with the owner.
            Vector3 localFacing = transform.InverseTransformDirection(new Vector3(facingDirection.x, facingDirection.y, 0f));
            float facingAngle = Mathf.Atan2(localFacing.y, localFacing.x) * Mathf.Rad2Deg;
            _vertices[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = facingAngle - half + (angleDegrees * i / segments);
                float rad = a * Mathf.Deg2Rad;
                var localDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                var worldDir = transform.TransformDirection(new Vector3(localDir.x, localDir.y, 0f));
                float dist = range;
                var hit = Physics2D.Raycast(origin, new Vector2(worldDir.x, worldDir.y).normalized, range, obstacleLayer);
                if (hit.collider != null) dist = hit.distance;
                _vertices[i + 1] = new Vector3(localDir.x * dist, localDir.y * dist, 0f);
            }
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        public void SetColour(Color colour)
        {
            if (_renderer != null && _renderer.material != null)
                _renderer.material.color = colour;
        }

        public void SetVisible(bool visible)
        {
            if (_renderer != null) _renderer.enabled = visible;
        }
    }
}
