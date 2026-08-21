using System.Collections;
using UnityEngine;

public class Muckroach : MonoBehaviour
{
    public enum State { Idle, ScaredFlee, Spacing, Lunge, Provoke, WallClimb }

    [Header("State")]
    public State currentState = State.Idle;

    [Header("References")]
    public Rigidbody2D rb;
    public Animator anim;
    public Transform player;
    public Transform wallCheck;
    public Transform groundCheck;

    [Header("Detection & Spacing")]
    public LayerMask playerLayer;
    public LayerMask groundLayer;
    public float aggroRange = 8f;
    public float targetLungeDistance = 5f; 
    public float maxVerticalReach = 3f;     
    [Header("Movement & Lunge")]
    public float moveSpeed = 4f;
    public float fleeSpeed = 6.5f;
    public Vector2 lungeForce = new Vector2(10f, 8f);
    public float wallClimbSpeed = 3f;

    [Header("Timers & Settings")]
    public float lungeCooldown = 0.5f;
    private float lastLungeTime;
    private bool isFacingRight = true;
    private bool isWokenUp = false;
    private bool isTouchingWall;
    private bool isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    void Update()
    {
        if (player == null) return;

        CheckSurroundings();
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float heightDifference = Mathf.Abs(transform.position.y - player.position.y);

        
        if (!isWokenUp && distToPlayer <= aggroRange)
        {
            StartCoroutine(WakeFleeAndReturnSequence());
            return;
        }

        if (!isWokenUp) return;

        
        if (currentState == State.Lunge || currentState == State.ScaredFlee)
        {
            return;
        }

        
        if (isTouchingWall && heightDifference > maxVerticalReach)
        {
            currentState = State.WallClimb;
        }
        else if (!isTouchingWall && heightDifference > maxVerticalReach && isGrounded)
        {
            currentState = State.Provoke;
        }
        else
        {
            currentState = State.Spacing;
        }

        ExecuteState();
    }

    void ExecuteState()
    {
        switch (currentState)
        {
            case State.WallClimb:
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                FacePlayer();
                anim.SetBool("IsWallClimbing", true);
                anim.SetBool("IsMoving", false);
                ClimbWall();
                break;

            case State.Spacing:
                anim.SetBool("IsProvoking", false);
                HandleSpacing();
                break;


            case State.Lunge:
                break;
        }
    }

    void HandleSpacing()
    {
        FacePlayer();

        float currentDist = Vector2.Distance(transform.position, player.position);

        
        if (Mathf.Abs(currentDist - targetLungeDistance) <= 0.8f && Time.time >= lastLungeTime + lungeCooldown)
        {
            StartCoroutine(PerformLungeAndRetreatSequence());
            return;
        }

        
        float directionToPlayer = Mathf.Sign(player.position.x - transform.position.x);
        float moveDir = (currentDist < targetLungeDistance) ? -directionToPlayer : directionToPlayer;
        rb.linearVelocity = new Vector2(moveDir * moveSpeed, rb.linearVelocity.y);
        anim.SetBool("LungeCharge", false);
        anim.SetBool("IsMoving", true);
    }

    
    IEnumerator WakeFleeAndReturnSequence()
    {
        isWokenUp = true;
        currentState = State.ScaredFlee;

        
        anim.SetTrigger("WakeUp");
        yield return new WaitForSeconds(0.3f);

        
        while (Vector2.Distance(transform.position, player.position) < aggroRange * 1.5f)
        {
            float fleeDir = Mathf.Sign(transform.position.x - player.position.x);
            SetFacingDirection(fleeDir > 0);
            rb.linearVelocity = new Vector2(fleeDir * fleeSpeed, rb.linearVelocity.y);
            anim.SetBool("LungeCharge", false);
            anim.SetBool("IsMoving", true);
            yield return null;
        }

        
        while (Vector2.Distance(transform.position, player.position) > targetLungeDistance + 0.5f)
        {
            float approachDir = Mathf.Sign(player.position.x - transform.position.x);
            SetFacingDirection(approachDir > 0);
            rb.linearVelocity = new Vector2(approachDir * fleeSpeed, rb.linearVelocity.y);
            anim.SetBool("LungeCharge", false);
            anim.SetBool("IsMoving", true);
            yield return null;
        }

       
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        anim.SetBool("IsMoving", false);

        
        StartCoroutine(PerformLungeAndRetreatSequence());
    }

    
    IEnumerator PerformLungeAndRetreatSequence()
    {
        currentState = State.Lunge;
        lastLungeTime = Time.time;

        
        FacePlayer();
        anim.SetBool("IsMoving", false);
        anim.ResetTrigger("JumpLunge");
        anim.SetBool("LungeCharge", true);
        anim.SetBool("IsWallClimbing", false);
        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(0.25f);

        anim.SetBool("LungeCharge", false);
        anim.SetTrigger("JumpLunge");
        float jumpDir = isFacingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(jumpDir * lungeForce.x, lungeForce.y);

        
        yield return new WaitForSeconds(0.15f);
        while (!isGrounded)
        {
            yield return null;
        }

        
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return new WaitForSeconds(0.15f);

        anim.SetBool("LungeCharge", true);
        anim.SetBool("IsMoving", true);

        while (Vector2.Distance(transform.position, player.position) < targetLungeDistance && !isTouchingWall)
        {
            FacePlayer();
            float retreatDir = isFacingRight ? -1f : 1f;
            rb.linearVelocity = new Vector2(retreatDir * moveSpeed, rb.linearVelocity.y);
            yield return null;
        }

        
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        anim.SetBool("IsMoving", false);

        currentState = State.Spacing;
    }

    void ClimbWall()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, wallClimbSpeed);
        anim.SetBool("IsWallClimbing", true);
    }

    void FacePlayer()
    {
        if (player == null) return;
        bool playerIsRight = player.position.x > transform.position.x;
        SetFacingDirection(playerIsRight);
    }

    void SetFacingDirection(bool faceRight)
    {
        if (isFacingRight != faceRight)
        {
            isFacingRight = faceRight;
            Vector3 scale = transform.localScale;
            scale.x = isFacingRight ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    void CheckSurroundings()
    {
        if (groundCheck != null)
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, 0.15f, groundLayer);

        if (wallCheck != null)
            isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, 0.2f, groundLayer);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.purple;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = Color.violet;
        Gizmos.DrawWireSphere(transform.position, targetLungeDistance);
    }
}
