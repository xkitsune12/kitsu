using JetBrains.Annotations;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Player : MonoBehaviour
{
    public Rigidbody2D rb;
    public Animator anim;
    public Transform groundCheck;
    public SpriteRenderer sr;

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckRadius = 0.15f;

    [Header("Movement")]
    public float moveSpeed = 8f;
    public float hardLandLock = 0.18f;
    public float runTurnThreshold = 3f;

    [Header("Jump")]
    public float jumpForce = 14f;

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.20f;

    [Header("Attack")]
    [SerializeField] private Transform AttackPoint;
    [SerializeField] private Transform DownAttackPoint;
    [SerializeField] private Transform UpAttackPoint;
    [SerializeField] private int attackCount;
    [SerializeField] private bool IsAttacking;
    [SerializeField] private float attackRadius;



    [Header("pogo")]
    [SerializeField] private bool IsLunging;
    [SerializeField] private bool HasBounced;
    [SerializeField] private int BounceCount = 0;
    [SerializeField] private LayerMask bounceLayer;
    [SerializeField] private Vector2 LungeSpeed = new Vector2(8f, 14f);
    [SerializeField] private float bounceforce = 10f;


    [Header("AttackEffectPrefab")]
    [SerializeField] private GameObject SlashAltEffect;
    [SerializeField] private GameObject SlashEffect;
    [SerializeField] private GameObject UpSlashEffect;
    [SerializeField] private GameObject DownSlashEffect;

    [Header("Wall")]
    public Transform wallCheck;
    public LayerMask wallLayer;
    public float wallCheckRadius = 0.2f;
    public float normalWallSlideSpeed = 2f;
    public float fastWallSlideSpeed = 5f; 
    public Vector2 wallJumpForce = new Vector2(8f, 14f);
    public float wallJumpDuration = 0.15f;
    public float verticalWallDashSpeed = 16f;
    private float wallCheckBufferTimer;
    private const float WALL_CHECK_BUFFER = 0.15f;

    [Header("Gravity")]
    private float jumpGravity = 1f;
    private float fallGravity = 3f;
    private float floatgravity = 0.5f;
    private float H;
    private float lastFallSpeed;
    private float fallspeedDampingChange;

   [SerializeField] private bool isGrounded;

    [SerializeField]private bool isTouchingWall;
    private bool isWallSliding;
    private bool isWallJumping;
    private bool canDoubleJump = true;
    private bool canAirDash = true;
    private bool isDashing;
    private bool isFloating;
    private bool canFloat;
    private bool isFacingRight;
    private bool isTurning = false;
    private bool isWallOnRight;

    private bool wasMoving;
    private bool movementLocked;
    private bool wasStationaryLastFrame = true;
    private bool hasDashedIntoWall;

    private int MaxAirDashes = 1;
    private int AirDashesLeft;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        
        AirDashesLeft = MaxAirDashes;

        if (cameramanager.instance != null)
        {
            fallspeedDampingChange = cameramanager.instance.FallSpeedDampTimeChange;
        }
    }

    void Update()
    {
        H = Input.GetAxisRaw("Horizontal");

        if (H != 0 && ((H > 0 && !isFacingRight) || (H < 0 && isFacingRight)))
        {
            DetermineTurnType();
        }

        wasStationaryLastFrame = Mathf.Abs(rb.linearVelocity.x) < 0.5f;

        if (H == 0)
        {
            anim.ResetTrigger("IdleTurn");
            anim.ResetTrigger("Turn");
        }

        if(Input.GetMouseButtonDown(0)) 
        {
            Attack();
        }


        if (cameramanager.instance != null)
        {
            if (rb.linearVelocity.y < fallspeedDampingChange && !cameramanager.instance.IsLerpingYDamping && !cameramanager.instance.LerpedFromPlayerFalling)
            {
                cameramanager.instance.LerpYDamping(true);
            }

            if (rb.linearVelocity.y >= -0.1f && !cameramanager.instance.IsLerpingYDamping && cameramanager.instance.LerpedFromPlayerFalling)
            {
                cameramanager.instance.LerpYDamping(false);
            }
        }

        GroundCheck();
        WallCheck();

        if (Input.GetKeyDown(KeyCode.Space) && !isDashing)
        {
            if (isGrounded)
            {
                Jump();
            }
            else if (isTouchingWall || wallCheckBufferTimer > 0)
            {
                bool isSteeringAway = (isWallOnRight && H < -0.1f) || (!isWallOnRight && H > 0.1f);

                if (isSteeringAway)
                {
                    StartCoroutine(WallJump());
                }
                else if (canDoubleJump)
                {
                    DoubleJump();
                    canDoubleJump = false;
                    canFloat = false;
                }
            }
            else if (!isGrounded && canDoubleJump)
            {
                DoubleJump();
                canDoubleJump = false;
                canFloat = false;
            }
        }

        if (Input.GetKeyUp(KeyCode.Space) && rb.linearVelocity.y >= 0.2f)
        {
            canFloat = true;
        }
        isFloating = canFloat && !canDoubleJump && !isGrounded && Input.GetKey(KeyCode.Space) && !isWallSliding;

        anim.SetBool("IsFloat", isFloating);

        if (isFloating)
        {
            Float();
        }

        if (Input.GetKeyDown(KeyCode.LeftShift) && !isDashing)
        {
            if (isGrounded)
            {
                StartCoroutine(Dash(false));
            }
            else if (canAirDash || isWallSliding)
            {
                canAirDash = false;
                StartCoroutine(Dash(true));
            }
        }

        UpdateAnimator();

        if (!isDashing && !isWallJumping)
            Flip();

        if (IsLunging)
        {
            CheckPogoHit();
        }
    }

    void FixedUpdate()
    {
        if ((isTurning || movementLocked) && !IsLunging)
        {
            
                 rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                 return;
        }

        if (isDashing)
            return;

        if (isWallJumping || isWallSliding)
        {
            isFloating = false;
        }


        if (isFloating && rb.linearVelocity.y < -1f)
        {
            rb.gravityScale = floatgravity;
        }
        else if (rb.linearVelocity.y < 0)
        {
            rb.gravityScale = fallGravity;
        }
        else
        {
            rb.gravityScale = jumpGravity;
        }

        if (isWallSliding)
        {
            
            float V = Input.GetAxisRaw("Vertical");
            bool holdingDown = V < -0.1f;

            
            float slideSpeed = (holdingDown && !hasDashedIntoWall)
                ? fastWallSlideSpeed
                : normalWallSlideSpeed;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -slideSpeed));
            canDoubleJump = true;
        }
        else
        {
            if (IsLunging)
                return;
            
            rb.linearVelocity = new Vector2(H * moveSpeed, rb.linearVelocity.y);

            
        }
    }

    void DetermineTurnType()
    {
        isFacingRight = !isFacingRight;

        bool isCurrentlyAnimatorIdle = anim.GetCurrentAnimatorStateInfo(0).IsName("Idle 1");
        bool isCurrentlyTurning = anim.GetCurrentAnimatorStateInfo(0).IsName("Turn To Idle");

        if (wasStationaryLastFrame && isCurrentlyAnimatorIdle)
        {
            anim.ResetTrigger("Turn");
            anim.ResetTrigger("IsRunning");
            anim.SetTrigger("IdleTurn");
            isTurning = true;
        }
        else if (isCurrentlyTurning && rb.linearVelocity.x >= 0)
        {
            anim.SetTrigger("Turn");
        }
        else
        {
            anim.ResetTrigger("IdleTurn");
            anim.ResetTrigger("IsRunning");
            anim.ResetTrigger("Turn");
            anim.SetTrigger("Turn");

            Vector3 scale = transform.localScale;
            scale.x = isFacingRight ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
          
    }

    void Attack()
    {
        if (IsAttacking || isDashing)
        return;
        float vertical = Input.GetAxisRaw("Vertical");
        IsAttacking = true;
        movementLocked = true;
        canAirDash = false;
        canDoubleJump= false;

        if(vertical > 0)
        {
            anim.SetTrigger("UpSlash");
            rb.linearVelocity = new Vector2(0, 0);
            
            return;
        }
        if(vertical < 0 && !isGrounded)
        {
            DownLunge();
            return;
        }
        attackCount++;

        if (attackCount == 1 || attackCount == 2)
        {
            anim.SetTrigger("AltSlash");
            

        }
        else if  (attackCount == 3)
        {
            anim.SetTrigger("Slash");
            
            attackCount = 0;


        }
    }

    public void UpSlash()
    {
      GameObject obj = Instantiate(UpSlashEffect, UpAttackPoint.position, UpAttackPoint.rotation);
        obj.transform.localScale = new Vector3(Mathf.Abs(obj.transform.localScale.x) * transform.localScale.x, obj.transform.localScale.y, obj.transform.localScale.z);
        Destroy(obj, 0.1f);
    }

   public void Slash()
    {
        GameObject obj = Instantiate(SlashEffect, AttackPoint.position, AttackPoint.rotation);
        obj.transform.localScale = new Vector3(Mathf.Abs(obj.transform.localScale.x) * transform.localScale.x, obj.transform.localScale.y, obj.transform.localScale.z);
        Destroy(obj, 0.1f);
    }

    public void SlashAlt()
    {
        GameObject obj = Instantiate(SlashAltEffect, AttackPoint.position, AttackPoint.rotation);
        obj.transform.localScale = new Vector3(Mathf.Abs(obj.transform.localScale.x) * transform.localScale.x, obj.transform.localScale.y, obj.transform.localScale.z);

        Destroy(obj, 0.2f);
    }

    public void DownSlash()
    {
        GameObject obj = Instantiate(DownSlashEffect, DownAttackPoint.position, DownAttackPoint.rotation);
        obj.transform.localScale = new Vector3(Mathf.Abs(obj.transform.localScale.x) * transform.localScale.x, obj.transform.localScale.y, obj.transform.localScale.z);
        Destroy(obj, 0.3f);
    }

    public void EndAttack()
    {
        IsAttacking = false;
        IsLunging = false;
        movementLocked = false;
        canAirDash = true;
        canDoubleJump = true;
        

    }

    void Jump()
    {
        isTurning = false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    void DownLunge()
    {
        Debug.Log("DownLunge called");
        IsAttacking = true;
        IsLunging = true;
        
        Debug.Log("IsLunging after setting: " + IsLunging);
        HasBounced = false;
        movementLocked = true;

        anim.SetTrigger("DownSlash");
    }

    public void StartLunge()
    {
        if (HasBounced) return;

        rb.linearVelocity = new Vector2(transform.localScale.x * -LungeSpeed.x, -LungeSpeed.y);
    }

    void CheckPogoHit()
    {
        Debug.Log("CheckPogoHit running");
        if (HasBounced)
            return;

        Collider2D hit = Physics2D.OverlapCircle(DownAttackPoint.position, attackRadius, bounceLayer);

        Debug.Log(hit);

        if (hit != null)
        {
            Bounce();
        }
    }

    void Bounce()
    {
        HasBounced = true;
        IsLunging = false;
        movementLocked = false;
        isFloating = false;

       
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceforce);

        
        canAirDash = true;
        AirDashesLeft = MaxAirDashes;

        IsAttacking = true;

        BounceCount++;
        if (BounceCount == 1)
        {
            anim.SetTrigger("Bounce1");
        }
        else
        {
            anim.SetTrigger("Bounce2");
            if (BounceCount >= 3)
                BounceCount = 0;
        }
    }



    void DoubleJump()
    {
        isTurning = false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        anim.SetTrigger("DoubleJump");
        canAirDash = true;
        AirDashesLeft--;
    }

    void Float()
    {
        rb.gravityScale = floatgravity;
        canAirDash = false;
    }

    private void WallCheck()
    { 

        if (wallCheck == null) return;

        
        isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, wallCheckRadius, wallLayer);

        if (isTouchingWall)
        {
            
            isWallOnRight = isFacingRight;
        }

        bool isFallingOrStatic = rb.linearVelocity.y <= 0.1f;
        bool holdingAwayFromWall = (isWallOnRight && H < -0.1f) || (!isWallOnRight && H > 0.1f);

       
        if (isTouchingWall && !isGrounded && isFallingOrStatic && !holdingAwayFromWall)
        {
            isWallSliding = true;
            canDoubleJump = false;
            wallCheckBufferTimer = WALL_CHECK_BUFFER;
            
        }
        else
        {
            wallCheckBufferTimer -= Time.deltaTime;
            if (wallCheckBufferTimer <= 0)
            {
                isWallSliding = false;

            }
        }
    }

    IEnumerator WallJump()
    {
        isWallJumping = true;
        isWallSliding = false;
        canDoubleJump = true;
        wallCheckBufferTimer = 0;
        isFloating = false;

        

       
        float jumpDirection = isWallOnRight ? -1f : 1f;

        
        rb.linearVelocity = new Vector2(wallJumpForce.x * jumpDirection, wallJumpForce.y);

       
        isFacingRight = (jumpDirection > 0);
        FlipSprite();

        
        yield return new WaitForSeconds(wallJumpDuration);

        isWallJumping = false;

        
    }

    IEnumerator Dash(bool airDash)
    {
        if (!IsAttacking)
        { 
            isDashing = true;
            float originalGravity = rb.gravityScale;
            rb.gravityScale = 0f;

            bool holdingTowardsWall = (isFacingRight && H > 0.1f) || (!isFacingRight && H < -0.1f);


            if (isTouchingWall && holdingTowardsWall && !isGrounded)
            {
                rb.linearVelocity = new Vector2(0f, verticalWallDashSpeed);
                hasDashedIntoWall = true;
                anim.SetTrigger("IsWallDash");

            }

            else if (Input.GetKey(KeyCode.S) && !isGrounded)
            {
                anim.SetTrigger("DashDown");
                rb.linearVelocity = Vector2.down * 20f;
            }

            else
            {
                float direction = isFacingRight ? 1f : -1f;
                anim.SetBool("IsDash", true);
                rb.linearVelocity = new Vector2(direction * dashSpeed, 0f);


                if (Physics2D.OverlapCircle(wallCheck.position, wallCheckRadius + 0.5f, wallLayer))
                {
                    hasDashedIntoWall = true;
                }
            }

            yield return new WaitForSeconds(dashDuration);

            isDashing = false;
            anim.SetBool("IsDash", false);
            rb.gravityScale = originalGravity;
        }
    }

    void Flip()
    {
        if (isDashing || isTurning || isWallSliding) return;

        if (!isGrounded)
        {
            if ((H > 0 && !isFacingRight) || (H < 0 && isFacingRight))
            {
                isFacingRight = !isFacingRight;
                FlipSprite();
            }
            return;
        }

        if ((H > 0 && !isFacingRight) || (H < 0 && isFacingRight))
        {
            DetermineTurnType();
        }
    }

    public void OnTurnCompleteEvent()
    {
        isTurning = false;
    }

    void GroundCheck()
    {
        bool wasGroundedLastFrame = isGrounded;

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (!isGrounded)
        {
            lastFallSpeed = rb.linearVelocity.y;
        }

        if (isGrounded)
        { 


            canDoubleJump = true;          
            AirDashesLeft = MaxAirDashes;  
            isWallSliding = false;
            isWallJumping = false;

        
            if (!wasGroundedLastFrame)
            {
                anim.ResetTrigger("IdleTurn");
                anim.ResetTrigger("Turn");
                isTurning = false;

                if (lastFallSpeed < -36f)
                {
                    anim.SetTrigger("HardLand");
                    StartCoroutine(LandingRecovery(hardLandLock));
                }
            }

            canAirDash = true;
            AirDashesLeft--;
        }
    }

    void UpdateAnimator()
    {
        wasMoving = Mathf.Abs(rb.linearVelocity.x) > 0.5f;

        anim.SetBool("IsRunning", Mathf.Abs(rb.linearVelocity.x) > 0.5f);
        anim.SetBool("InAir", !isGrounded);
        anim.SetBool("IsFall", rb.linearVelocity.y < -0.1f && !isFloating && !isWallSliding);
        anim.SetBool("IsWallSliding", isWallSliding);
    }

    public void FlipSprite()
    {
        Vector3 scale = transform.localScale;
        scale.x = isFacingRight ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    IEnumerator LandingRecovery(float time)
    {
        movementLocked = true;
        yield return new WaitForSeconds(time);
        movementLocked = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
        if (wallCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(wallCheck.position, wallCheckRadius);


        }
        if (DownAttackPoint == null)
            return;
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(DownAttackPoint.position, attackRadius);
        }



    }
}



