using UnityEngine;
using Core.Constants;
using Core.Events;

namespace Environment.Platforms
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FallingPlatform : MonoBehaviour
    {
        [SerializeField] float fallDelay = 1f, destroyDelay = 2f;
        [SerializeField] Rigidbody2D rb;

        Vector3 startPosition;
        Quaternion startRotation;
        float timer;
        bool falling;

        void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            // Subscribed for the object's whole lifetime: an inactive, fallen platform must still hear
            // the respawn event to put itself back for the next attempt.
            EventBus.Subscribe<PlayerRespawnEvent>(OnPlayerRespawn);
        }

        void Start()
        {
            if (rb != null) rb.bodyType = RigidbodyType2D.Static;
        }

        void OnDestroy() => EventBus.Unsubscribe<PlayerRespawnEvent>(OnPlayerRespawn);

        void Update()
        {
            if (!falling || rb == null) return;
            // Timer runs from first contact: drops after fallDelay, deactivates after a further destroyDelay of falling.
            timer += Time.deltaTime;
            if (timer >= fallDelay + destroyDelay)
            {
                gameObject.SetActive(false);
                return;
            }
            if (timer >= fallDelay && rb.bodyType == RigidbodyType2D.Static)
                rb.bodyType = RigidbodyType2D.Dynamic;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag(GameConstants.Tags.Player))
                falling = true;
        }

        void OnPlayerRespawn(PlayerRespawnEvent _)
        {
            if (rb == null) return;
            falling = false;
            timer = 0f;
            // Clear momentum before restoring the body so the platform doesn't keep its fall velocity.
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Static;
            transform.SetPositionAndRotation(startPosition, startRotation);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }
    }
}
