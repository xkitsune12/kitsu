using UnityEngine;

public class PhantomPinProjectile : MonoBehaviour
{
    public float flightSpeed = 22f;
    public float lifetime = 4f;
    private Rigidbody2D pinRb;
    private Collider2D pinCollider;
    private bool hasStopped = false;
    private bool hitPlayer = false;

    void Awake()
    {
        pinRb = GetComponent<Rigidbody2D>();
        pinCollider = GetComponent<Collider2D>();

        if (pinRb != null)
        {
            pinRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            pinRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    // Straight throw that stops automatically when it reaches the target destination (even in mid-air)
    public void InitializeToPosition(Vector2 direction, Vector3 targetPosition)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (pinRb != null)
        {
            pinRb.linearVelocity = direction.normalized * flightSpeed;
            pinRb.angularVelocity = 0f;
            pinRb.gravityScale = 0f;
        }

        // Calculate exact travel time to player/target position so it freezes right there in mid-air
        float distance = Vector2.Distance(transform.position, targetPosition);
        float travelTime = distance / flightSpeed;
        Invoke(nameof(StopPin), Mathf.Max(0.05f, travelTime));

        Destroy(gameObject, lifetime);
    }

    // Standard un-capped straight throw (stops only on collision with ground/walls)
    public void InitializeStraight(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (pinRb != null)
        {
            pinRb.linearVelocity = direction.normalized * flightSpeed;
            pinRb.angularVelocity = 0f;
            pinRb.gravityScale = 0f;
        }
        Destroy(gameObject, lifetime);
    }

    public bool DidHitPlayer()
    {
        return hitPlayer;
    }

    public void StopPin()
    {
        if (hasStopped) return;
        hasStopped = true;

        if (pinRb != null)
        {
            pinRb.linearVelocity = Vector2.zero;
            pinRb.angularVelocity = 0f;
            pinRb.bodyType = RigidbodyType2D.Kinematic; // Freezes dead in mid-air or ground
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasStopped) return;
        if (collision.gameObject.CompareTag("Boss") || collision.gameObject.CompareTag("Enemy")) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            hitPlayer = true;
            hasStopped = true;
            Destroy(gameObject); // Destroys immediately on player hit, failing Phantom's retrieval
        }
        else if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Wall") || collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            StopPin(); // Freezes instantly against walls or ground
        }
    }
}