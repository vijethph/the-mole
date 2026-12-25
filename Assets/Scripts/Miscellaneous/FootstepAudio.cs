using UnityEngine;
using UnityEngine.AI;

namespace TheMole.Miscellaneous
{
    /// <summary>
    /// Velocity-driven footsteps (Kenney RPG Audio clips, own AudioSource so
    /// no AudioManager list changes are needed). Rate scales with speed;
    /// spatial blend lets you HEAR nearby guards before you see them.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private float baseStepInterval = 0.42f;
        [SerializeField] private float minSpeed = 0.2f;
        [SerializeField, Range(0f, 1f)] private float volume = 0.25f;
        [SerializeField, Range(0f, 1f)] private float spatialBlend = 0.6f;

        private AudioSource _source;
        private NavMeshAgent _agent;
        private Rigidbody2D _rb;
        private float _timer;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = spatialBlend;
            _source.minDistance = 3f;
            _source.maxDistance = 14f;
            _agent = GetComponentInParent<NavMeshAgent>();
            _rb = GetComponentInParent<Rigidbody2D>();
        }

        private void Update()
        {
            if (clips is null || clips.Length == 0) return;

            Vector2 velocity = _agent != null
                ? (Vector2)_agent.velocity
                : (_rb != null ? _rb.velocity : Vector2.zero);

            if (velocity.magnitude <= minSpeed) return;

            _timer -= Time.deltaTime * (velocity.magnitude / 3f);
            if (_timer > 0f) return;

            _timer = baseStepInterval;
            _source.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
        }
    }
}
