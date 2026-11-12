using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    [Header("Hitbox Settings")]
    public float damage = 1f;
    public LayerMask targetLayer;

    private Collider2D hitboxCollider;

    void Awake()
    {
        hitboxCollider = GetComponent<Collider2D>();
        if (hitboxCollider != null)
        {
            hitboxCollider.isTrigger = true;
            hitboxCollider.enabled = false; // Starts disabled until activated by an attack routine
        }
    }

    public void EnableHitbox()
    {
        if (hitboxCollider != null) hitboxCollider.enabled = true;
    }

    public void DisableHitbox()
    {
        if (hitboxCollider != null) hitboxCollider.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Check if the collided object is on the target layer (e.g., Player)
        if (((1 << collision.gameObject.layer) & targetLayer) != 0)
        {
            CharacterHurtbox hurtbox = collision.GetComponent<CharacterHurtbox>();
            if (hurtbox != null)
            {
                Vector2 attackDir = (collision.transform.position - transform.position).normalized;
                hurtbox.TakeDamage(damage, attackDir);
            }
        }
    }
}
