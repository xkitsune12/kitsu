using UnityEngine;

public class CharacterHurtbox : MonoBehaviour
{
    [Header("Component References")]
    public Phantom bossController; // Drag PhantomBossController here (leave empty for Player)
    private Rigidbody2D rb;

    [Header("Hurtbox Settings")]
    public bool isPlayer = false;
    public float knockbackForce = 10f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        // Auto-locate controller if placed on the boss parent object
        if (!isPlayer && bossController == null)
        {
            bossController = GetComponentInParent<Phantom>();
        }
    }

    public void TakeDamage(float damageAmount, Vector2 attackDirection)
    {
        // 1. Boss Guarding Check (Cross Stitch Counter Trigger)
        if (!isPlayer && bossController != null && bossController.isGuarding)
        {
            bossController.OnHitWhileGuarding();
            return; // Prevent taking damage during parry stance
        }

        // 2. Health Reduction
        if (!isPlayer && bossController != null)
        {
            bossController.currentHealth -= damageAmount;
            if (bossController.currentHealth <= 0)
            {
                bossController.currentHealth = 0;
                // Add Boss Death logic here if needed
            }
        }
        else if (isPlayer)
        {
            // Add Player Health reduction logic here (e.g., PlayerHealth.Instance.TakeDamage(damageAmount);)
        }

        // 3. Knockback Force
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(attackDirection.normalized * knockbackForce, ForceMode2D.Impulse);
        }
    }
}