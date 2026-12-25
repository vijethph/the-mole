using UnityEngine;
using UnityEngine.AI;

namespace TheMole.Miscellaneous
{
    /// <summary>
    /// 4-direction walk animation for top-down characters (Kenney RPG Urban
    /// character sprites). Direction comes from movement velocity (NavMeshAgent
    /// for guards, Rigidbody2D for the thief); West reuses the East sprite
    /// mirrored. When the owner rotates (guards face their transform.up), the
    /// sprite holder counter-rotates so the directional art stays upright.
    /// </summary>
    public class TopDownCharacterAnimator : MonoBehaviour
    {
        [Header("Frames (South / North / East)")]
        [SerializeField] private Sprite[] framesSouth = new Sprite[2];
        [SerializeField] private Sprite[] framesNorth = new Sprite[2];
        [SerializeField] private Sprite[] framesEast = new Sprite[2];

        [Header("Motion")]
        [SerializeField] private float framesPerSecond = 6f;
        [SerializeField] private float minSpeed = 0.15f;
        [Tooltip("Owner rotates its transform to face movement (guards). Counter-rotate the sprite to keep the art upright.")]
        [SerializeField] private bool counterRotateOwner = false;

        private SpriteRenderer _renderer;
        private Transform _spriteHolder;
        private NavMeshAgent _agent;
        private Rigidbody2D _rb;
        private int _lastDirIndex = 0; // 0=S 1=N 2=E 3=W
        private float _cycleTimer;

        private enum Dir { South = 0, North = 1, East = 2, West = 3 }

        private void Awake()
        {
            _renderer = GetComponentInChildren<SpriteRenderer>();
            _spriteHolder = _renderer != null ? _renderer.transform : null;
            _agent = GetComponentInParent<NavMeshAgent>();
            _rb = GetComponentInParent<Rigidbody2D>();
        }

        private void LateUpdate()
        {
            if (_renderer == null) return;

            // Keep directional art upright when the owner rotates (guards).
            if (counterRotateOwner && _spriteHolder != null)
                _spriteHolder.localRotation = Quaternion.Inverse(transform.localRotation);

            Vector2 velocity = _agent != null
                ? (Vector2)_agent.velocity
                : (_rb != null ? _rb.velocity : Vector2.zero);

            if (velocity.magnitude > minSpeed)
            {
                if (Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y))
                    _lastDirIndex = (int)(velocity.x >= 0f ? Dir.East : Dir.West);
                else
                    _lastDirIndex = (int)(velocity.y >= 0f ? Dir.North : Dir.South);
            }

            bool moving = velocity.magnitude > minSpeed;
            Sprite[] row = _lastDirIndex switch
            {
                (int)Dir.North => framesNorth,
                (int)Dir.East => framesEast,
                (int)Dir.West => framesEast, // mirrored below
                _ => framesSouth,
            };

            if (row == null || row.Length == 0 || row[0] == null) return;

            if (moving)
            {
                _cycleTimer += Time.deltaTime * framesPerSecond;
                int frame = ((int)_cycleTimer) % Mathf.Max(1, row.Length);
                _renderer.sprite = row[frame];
            }
            else
            {
                _cycleTimer = 0f;
                _renderer.sprite = row[0];
            }

            _renderer.flipX = _lastDirIndex == (int)Dir.West;
        }
    }
}
