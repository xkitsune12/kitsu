using UnityEngine;
using System.Collections;

public class Phantom : MonoBehaviour
{
    public enum State { Idle, Telegraph, Attack, Recovery, Stun, Dead }

    [Header("State & Target")]
    public State currentState = State.Idle;
    public Transform target;
    public Transform arenaLeftBoundary;
    public Transform arenaRightBoundary;

    [Header("Combat Attributes")]
    public float maxHealth = 455f;
    public float currentHealth;
    public bool isGuarding = false;
    public float dashSpeed = 28f;
    public LayerMask groundLayer;

    [Header("Hitboxes")]
    public AttackHitbox weaponHitbox;
    public AttackHitbox lightfallHitbox;

    [Header("Projectiles")]
    public GameObject pinProjectilePrefab;
    public Transform pinSpawnPoint;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private static readonly int AnimIdle = Animator.StringToHash("011_Idle");
    private static readonly int AnimRecover = Animator.StringToHash("002_Recover");
    private static readonly int AnimDragoonDive = Animator.StringToHash("003_Dragoon_Dive");
    private static readonly int AnimDragoonLand = Animator.StringToHash("004_Dragoon_Land");
    private static readonly int AnimEvade = Animator.StringToHash("005_Evade");
    private static readonly int AnimDashRun = Animator.StringToHash("17_Run");
    private static readonly int AnimParryAntic = Animator.StringToHash("012_Parry_Antic");
    private static readonly int AnimParryStance = Animator.StringToHash("013_Parry_Stance");
    private static readonly int AnimParryHit = Animator.StringToHash("014_Parry_Hit");
    private static readonly int AnimThrowAntic = Animator.StringToHash("020_Throw_Antic");
    private static readonly int AnimStab1 = Animator.StringToHash("021_Stab_1");
    private static readonly int AnimStab2 = Animator.StringToHash("022_Stab_2");
    private static readonly int AnimStab3 = Animator.StringToHash("023_Stab_3");
    private static readonly int AnimStunAir = Animator.StringToHash("024_Stun_Air");
    private static readonly int AnimStunLand = Animator.StringToHash("025_Stun_Land");
    private static readonly int AnimTeleIn = Animator.StringToHash("026_Tele_In");
    private static readonly int AnimThrow = Animator.StringToHash("027_Throw");
    private static readonly int AnimTeleOut = Animator.StringToHash("028_Tele_Out");
    private static readonly int AnimDashSlash = Animator.StringToHash("033_Dash_Slash");
    private static readonly int AnimStunRecover = Animator.StringToHash("046_Stun_Recover");
    private static readonly int AnimDragoonAntic = Animator.StringToHash("048_Dragoon_Antic");
    private static readonly int AnimFinalParryAppear = Animator.StringToHash("053_Final_Parry_Appear");
    private static readonly int AnimDeathStagger = Animator.StringToHash("067_Death_Stagger");

    void Start()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        StartCoroutine(BossBehaviorLoop());
    }

    void Update()
    {
        EnforceArenaBounds();
        PreventWallSlide();
    }

    void EnforceArenaBounds()
    {
        if (arenaLeftBoundary != null && arenaRightBoundary != null)
        {
            float clampedX = Mathf.Clamp(transform.position.x, arenaLeftBoundary.position.x, arenaRightBoundary.position.x);
            transform.position = new Vector2(clampedX, transform.position.y);
        }
    }

    void PreventWallSlide()
    {
        if (rb != null && rb.gravityScale == 0f)
        {
            RaycastHit2D leftHit = Physics2D.Raycast(transform.position, Vector2.left, 0.6f, groundLayer);
            RaycastHit2D rightHit = Physics2D.Raycast(transform.position, Vector2.right, 0.6f, groundLayer);
            if ((leftHit.collider != null && rb.linearVelocity.x < 0) || (rightHit.collider != null && rb.linearVelocity.x > 0))
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            }
        }
    }

    IEnumerator BossBehaviorLoop()
    {
        yield return new WaitForSeconds(0.8f);

        while (currentHealth > 0)
        {
            FaceTarget();

            float distance = Vector2.Distance(transform.position, target.position);
            float roll = Random.value;

            if (distance < 3.5f && roll < 0.30f)
            {
                yield return StartCoroutine(FullStabComboRoutine());
            }
            else if (roll < 0.55f)
            {
                yield return StartCoroutine(DashRunAttackRoutine());
            }
            else if (roll < 0.72f)
            {
                yield return StartCoroutine(MistyStepTeleportRoutine());
            }
            else if (roll < 0.85f)
            {
                yield return StartCoroutine(PinThrowAndRetrieveRoutine());
            }
            else if (distance < 3.5f && roll < 0.91f)
            {
                yield return StartCoroutine(CrossStitchRoutine());
            }
            else if (roll < 0.97f)
            {
                yield return StartCoroutine(AerialPinThrowRoutine());
            }
            else
            {
                yield return StartCoroutine(StandardDragonDiveRoutine());
            }

            currentState = State.Idle;
            if (animator != null) animator.Play(AnimIdle);
            yield return new WaitForSeconds(Random.Range(0.1f, 0.2f));
        }
    }

    void FaceTarget()
    {
        if (target == null) return;
        if (target.position.x > transform.position.x)
            transform.rotation = Quaternion.Euler(0, 0, 0);
        else
            transform.rotation = Quaternion.Euler(0, 180, 0);
    }

    IEnumerator FullStabComboRoutine()
    {
        currentState = State.Telegraph;
        if (animator != null) animator.Play(AnimStab1);
        yield return new WaitForSeconds(0.08f);

        currentState = State.Attack;

        if (animator != null) animator.Play(AnimStab1);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.05f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        if (animator != null) animator.Play(AnimStab2);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.05f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        if (animator != null) animator.Play(AnimStab3);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.07f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        if (IsPlayerBehind())
        {
            if (animator != null) animator.Play(AnimEvade);
            Vector2 retreatDir = (transform.position - target.position).normalized;
            rb.linearVelocity = new Vector2(retreatDir.x * 14f, rb.linearVelocity.y);
            yield return new WaitForSeconds(0.08f);
            rb.linearVelocity = Vector2.zero;
        }

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.08f);
    }

    bool IsPlayerBehind()
    {
        if (target == null) return false;
        float dot = Vector2.Dot(transform.right, (target.position - transform.position).normalized);
        return dot < 0f;
    }

    IEnumerator DashRunAttackRoutine()
    {
        currentState = State.Telegraph;
        if (animator != null) animator.Play(AnimDashRun);
        yield return new WaitForSeconds(0.06f);

        currentState = State.Attack;
        FaceTarget();
        Vector2 dashDir = (transform.rotation.eulerAngles.y == 0) ? Vector2.right : Vector2.left;
        rb.linearVelocity = dashDir * dashSpeed;

        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.15f);

        if (animator != null) animator.Play(AnimDashSlash);
        yield return new WaitForSeconds(0.1f);

        rb.linearVelocity = Vector2.zero;
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.08f);
    }

    IEnumerator MistyStepTeleportRoutine()
    {
        currentState = State.Telegraph;
        if (animator != null) animator.Play(AnimTeleOut);
        yield return new WaitForSeconds(0.05f);

        if (spriteRenderer != null) spriteRenderer.enabled = false;
        yield return new WaitForSeconds(0.04f);

        currentState = State.Attack;
        if (target != null)
        {
            float closeOffset = (Random.value > 0.5f) ? Random.Range(1.8f, 2.6f) : Random.Range(-2.6f, -1.8f);
            transform.position = new Vector2(target.position.x + closeOffset, target.position.y);
            FaceTarget();
        }

        if (spriteRenderer != null) spriteRenderer.enabled = true;
        if (animator != null) animator.Play(AnimTeleIn);
        yield return new WaitForSeconds(0.06f);

        if (animator != null) animator.Play(AnimStab1);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.06f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.08f);
    }

    // --- Ground Pin Throw ---
    IEnumerator PinThrowAndRetrieveRoutine()
    {
        currentState = State.Telegraph;

        if (target != null && Vector2.Distance(transform.position, target.position) < 3.5f)
        {
            if (animator != null) animator.Play(AnimTeleOut);
            yield return new WaitForSeconds(0.06f);
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            yield return new WaitForSeconds(0.05f);

            float farOffset = (Random.value > 0.5f) ? 7.0f : -7.0f;
            transform.position = new Vector2(target.position.x + farOffset, target.position.y);
            FaceTarget();

            if (spriteRenderer != null) spriteRenderer.enabled = true;
            if (animator != null) animator.Play(AnimTeleIn);
            yield return new WaitForSeconds(0.08f);
        }

        if (animator != null) animator.Play(AnimThrowAntic);
        yield return new WaitForSeconds(0.35f);

        currentState = State.Attack;
        if (animator != null) animator.Play(AnimThrow);

        GameObject pinnedObj = null;
        PhantomPinProjectile pinComponent = null;
        if (pinProjectilePrefab != null && pinSpawnPoint != null)
        {
            pinnedObj = Instantiate(pinProjectilePrefab, pinSpawnPoint.position, Quaternion.identity);
            pinComponent = pinnedObj.GetComponent<PhantomPinProjectile>();
            if (pinComponent != null && target != null)
            {
                Vector2 dir = (target.position - pinSpawnPoint.position).normalized;
                pinComponent.InitializeStraight(dir);
            }
        }

        yield return new WaitForSeconds(0.5f);

        if (pinnedObj != null && pinComponent != null)
        {
            if (!pinComponent.DidHitPlayer())
            {
                if (animator != null) animator.Play(AnimDashRun);

                float retrieveTimer = 0f;
                while (pinnedObj != null && pinComponent != null && !pinComponent.DidHitPlayer() && retrieveTimer < 1.5f)
                {
                    Vector3 pinPos = pinnedObj.transform.position;
                    Vector2 moveDir = (pinPos - transform.position).normalized;

                    rb.linearVelocity = new Vector2(moveDir.x * dashSpeed, moveDir.y * dashSpeed);

                    if (Vector2.Distance(transform.position, pinPos) < 1.0f)
                    {
                        Destroy(pinnedObj);
                        break;
                    }

                    retrieveTimer += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                Destroy(pinnedObj);
            }
            rb.linearVelocity = Vector2.zero;
        }

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.1f);
    }

    // --- Aerial Pin Throw ---
    IEnumerator AerialPinThrowRoutine()
    {
        currentState = State.Telegraph;

        if (target != null && Vector2.Distance(transform.position, target.position) < 4.0f)
        {
            if (animator != null) animator.Play(AnimTeleOut);
            yield return new WaitForSeconds(0.06f);
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            yield return new WaitForSeconds(0.05f);

            float farOffset = (Random.value > 0.5f) ? 7.5f : -7.5f;
            transform.position = new Vector2(target.position.x + farOffset, target.position.y);
            FaceTarget();

            if (spriteRenderer != null) spriteRenderer.enabled = true;
            if (animator != null) animator.Play(AnimTeleIn);
            yield return new WaitForSeconds(0.08f);
        }

        if (animator != null) animator.Play(AnimDragoonAntic);
        yield return new WaitForSeconds(0.3f);

        currentState = State.Attack;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(0, 18f);
        yield return new WaitForSeconds(0.3f);

        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.15f);

        GameObject pinnedObj = null;
        PhantomPinProjectile pinComponent = null;
        if (pinProjectilePrefab != null && pinSpawnPoint != null)
        {
            pinnedObj = Instantiate(pinProjectilePrefab, pinSpawnPoint.position, Quaternion.identity);
            pinComponent = pinnedObj.GetComponent<PhantomPinProjectile>();
            if (pinComponent != null && target != null)
            {
                Vector3 targetPos = target.position;
                Vector2 dir = (targetPos - pinSpawnPoint.position).normalized;
                pinComponent.InitializeToPosition(dir, targetPos); // Freezes at target position
            }
        }

        yield return new WaitForSeconds(0.5f);

        if (pinnedObj != null && pinComponent != null)
        {
            if (!pinComponent.DidHitPlayer())
            {
                if (animator != null) animator.Play(AnimDashRun);

                float retrieveTimer = 0f;
                while (pinnedObj != null && pinComponent != null && !pinComponent.DidHitPlayer() && retrieveTimer < 1.8f)
                {
                    Vector3 pinPos = pinnedObj.transform.position;
                    Vector2 moveDir = (pinPos - transform.position).normalized;

                    rb.linearVelocity = moveDir * dashSpeed;

                    if (Vector2.Distance(transform.position, pinPos) < 1.0f)
                    {
                        Destroy(pinnedObj);
                        break;
                    }

                    retrieveTimer += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                Destroy(pinnedObj);
            }
            rb.linearVelocity = Vector2.zero;
        }

        rb.gravityScale = 1f;

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.1f);
    }

    IEnumerator CrossStitchRoutine()
    {
        currentState = State.Telegraph;
        isGuarding = true;
        if (animator != null) animator.Play(AnimParryAntic);
        yield return new WaitForSeconds(0.06f);

        currentState = State.Attack;
        if (animator != null) animator.Play(AnimParryStance);
        yield return new WaitForSeconds(0.35f);

        isGuarding = false;
        currentState = State.Recovery;
        yield return new WaitForSeconds(0.08f);
    }

    public void OnHitWhileGuarding()
    {
        StopAllCoroutines();
        StartCoroutine(CrossStitchCounterRoutine());
    }

    IEnumerator CrossStitchCounterRoutine()
    {
        currentState = State.Attack;
        isGuarding = false;
        if (animator != null) animator.Play(AnimParryHit);
        yield return new WaitForSeconds(0.06f);

        if (animator != null) animator.Play(AnimFinalParryAppear);
        yield return new WaitForSeconds(0.08f);

        if (animator != null) animator.Play(AnimStab1);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.05f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        if (animator != null) animator.Play(AnimStab2);
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
        yield return new WaitForSeconds(0.05f);
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        currentState = State.Idle;
        if (animator != null) animator.Play(AnimIdle);
        StartCoroutine(BossBehaviorLoop());
    }

    IEnumerator StandardDragonDiveRoutine()
    {
        currentState = State.Telegraph;

        if (target != null && Vector2.Distance(transform.position, target.position) < 3.0f)
        {
            if (animator != null) animator.Play(AnimTeleOut);
            yield return new WaitForSeconds(0.05f);

            if (spriteRenderer != null) spriteRenderer.enabled = false;
            yield return new WaitForSeconds(0.04f);

            float safeOffset = (Random.value > 0.5f) ? Random.Range(4f, 6f) : Random.Range(-6f, -4f);
            transform.position = new Vector2(target.position.x + safeOffset, target.position.y);
            FaceTarget();

            if (spriteRenderer != null) spriteRenderer.enabled = true;
            if (animator != null) animator.Play(AnimTeleIn);
            yield return new WaitForSeconds(0.06f);
        }

        if (animator != null) animator.Play(AnimDragoonAntic);
        yield return new WaitForSeconds(0.25f);

        if (spriteRenderer != null) spriteRenderer.enabled = false;
        yield return new WaitForSeconds(0.06f);

        if (target != null)
        {
            transform.position = new Vector2(target.position.x, target.position.y + 7.5f);
        }
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        if (animator != null) animator.Play(AnimDragoonDive);
        yield return new WaitForSeconds(0.3f);

        currentState = State.Attack;
        if (lightfallHitbox != null) lightfallHitbox.EnableHitbox();

        float diveTimer = 0f;
        while (diveTimer < 1.5f)
        {
            rb.linearVelocity = new Vector2(0, -50f);

            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 1.2f, groundLayer);
            if (hit.collider != null)
            {
                break;
            }

            diveTimer += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = Vector2.zero;
        if (lightfallHitbox != null) lightfallHitbox.DisableHitbox();

        if (animator != null) animator.Play(AnimDragoonLand);
        if (lightfallHitbox != null)
        {
            lightfallHitbox.EnableHitbox();
            yield return new WaitForSeconds(0.12f);
            lightfallHitbox.DisableHitbox();
        }

        currentState = State.Recovery;
        if (animator != null) animator.Play(AnimRecover);
        yield return new WaitForSeconds(0.2f);
    }

    public void TriggerStun()
    {
        StopAllCoroutines();
        StartCoroutine(StunRoutine());
    }

    IEnumerator StunRoutine()
    {
        currentState = State.Stun;
        isGuarding = false;
        rb.gravityScale = 1f;

        if (animator != null) animator.Play(AnimStunAir);
        yield return new WaitForSeconds(0.15f);

        if (animator != null) animator.Play(AnimStunLand);
        yield return new WaitForSeconds(1.0f);

        if (animator != null) animator.Play(AnimStunRecover);
        yield return new WaitForSeconds(0.2f);

        currentState = State.Idle;
        if (animator != null) animator.Play(AnimIdle);
        StartCoroutine(BossBehaviorLoop());
    }

    public void TriggerDeath()
    {
        StopAllCoroutines();
        currentState = State.Dead;
        rb.gravityScale = 1f;
        if (animator != null) animator.Play(AnimDeathStagger);
        rb.linearVelocity = Vector2.zero;
    }
}