using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 10f;
    [SerializeField, Min(0f)] private float jumpForce = 20f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string runningParameter = "isRunning";
    [SerializeField] private string jumpingParameter = "isJumping";
    [SerializeField] private string damageParameter = "Damage";
    [SerializeField] private string deathParameter = "Death";
    [SerializeField, Min(0f)] private float deathAnimationDuration = 0.55f;

    [Header("References")]
    [SerializeField] private Health health;
    [SerializeField] private GameOverMenu gameOverMenu;

    private Rigidbody2D rb;
    private PlayerGrapple grapple;
    private PlayerAbilities abilities;
    private PlayerCombat combat;
    private bool isGrounded;
    private bool isDead;
    private bool controlsLocked;
    private float defaultGravityScale;
    public bool IsControlLocked => controlsLocked || isDead;
    public bool HasForcedMotion => IsControlLocked || Time.time < bossThrowUntil;
    public bool IsGrounded => isGrounded;
    private float nextStep, airTime;
    private float ignoreGroundUntil;
    private float bossThrowUntil;
    private bool landedOnce;
    private float lastGroundedTime = float.NegativeInfinity;
    private float jumpBufferedUntil;
    private readonly HashSet<Collider2D> groundContacts = new HashSet<Collider2D>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        defaultGravityScale = rb.gravityScale;
        grapple = GetComponent<PlayerGrapple>();
        abilities = GetComponent<PlayerAbilities>();
        combat = GetComponent<PlayerCombat>();

        if (animator == null)
            animator = GetComponent<Animator>();
        if (health == null)
            health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<Health>();
        if (health != null)
        {
            health.Damaged += OnPlayerDamaged;
            health.Died += OnPlayerDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= OnPlayerDamaged;
            health.Died -= OnPlayerDied;
        }
    }

    private void Update()
    {
        if(isGrounded)airJumpUsed=false;
        if (isDead || controlsLocked || Time.timeScale <= 0 || (abilities && abilities.IsBusy))
            return;

        if (Time.time < bossThrowUntil || (grapple != null && grapple.IsGrappling)) return;
        var waterArms=GetComponent<Aterna.Batava.BatavaArms>();
        if(waterArms&&waterArms.Swimming){float direction=Input.GetAxisRaw("Horizontal");if(Mathf.Abs(direction)>.01f)Flip(direction);return;}
        HandleMovement();
        HandleJump();
        if (!isGrounded) airTime += Time.deltaTime;
        else if (Mathf.Abs(rb.velocity.x) > .5f && Time.time >= nextStep)
        {
            Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Step, transform.position);
            nextStep = Time.time + Random.Range(.28f, .34f);
        }
    }

    private void HandleMovement()
    {
        float moveInput = Input.GetAxisRaw("Horizontal");
        var defence=GetComponent<PlayerDefence>();
        rb.velocity = new Vector2(moveInput * moveSpeed * (defence&&defence.Blocking?.3f:1), rb.velocity.y);

        if (animator != null)
        {
            animator.SetBool(
                runningParameter,
                Mathf.Abs(moveInput) > 0.01f && isGrounded
            );
        }

        if (Mathf.Abs(moveInput) > 0.01f && (!combat || !combat.HasAttackPose))
            Flip(moveInput);
    }

    private void HandleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space)) jumpBufferedUntil = Time.time + .12f;
        if (jumpBufferedUntil > Time.time) TryJump();
        if (Input.GetKeyUp(KeyCode.Space) && rb.velocity.y > 0f)
            rb.velocity = new Vector2(rb.velocity.x,rb.velocity.y*.55f);
    }

    public bool TryJump()
    {
        var defence=GetComponent<PlayerDefence>();if(defence&&defence.TryWallJump())return true;
        var waterArms=GetComponent<Aterna.Batava.BatavaArms>();if(waterArms&&waterArms.Swimming)return false;
        bool extraJump = !VesperPlayer.Selected && !isGrounded && Time.time-lastGroundedTime>.1f && !airJumpUsed && GetComponent<Aterna.Arama.AramaMastery>() && Aterna.Arama.AramaProgress.DoubleJumpUnlocked;
        if ((isGrounded || Time.time-lastGroundedTime <= .1f || extraJump) && !isDead && !controlsLocked && Time.timeScale > 0f && (!abilities || !abilities.IsBusy) &&
            Time.time >= bossThrowUntil && (!grapple || !grapple.IsGrappling))
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce); Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Jump, transform.position);
            if(extraJump){airJumpUsed=true;LastAirJumpAt=Time.time;Aterna.Arama.BriarBurst.Spawn(transform.position,Vector2.down,8);}
            groundContacts.Clear();
            isGrounded = false;
            lastGroundedTime = float.NegativeInfinity;
            jumpBufferedUntil = 0f;
            ignoreGroundUntil = Time.time + 0.12f;

            if (animator != null)
            {
                animator.SetBool(runningParameter, false);
                animator.SetBool(jumpingParameter, true);
            }
            return true;
        }
        return false;
    }
    private bool airJumpUsed;
    public float LastAirJumpAt{get;private set;}=-100;

    // The transform is also changed by wall rebounds and scripted encounters.
    // Derive facing from the actual transform instead of keeping a second, stale flag.
    public void FaceDirection(float direction)
    {
        if(Mathf.Abs(direction)<.01f)return;
        Vector3 scale=transform.localScale;
        scale.x=Mathf.Abs(scale.x)*(direction<0?-1:1);
        transform.localScale=scale;
    }
    private void Flip(float moveInput){FaceDirection(moveInput);}

    private void OnPlayerDamaged(float damage)
    {
        if (!isDead && animator != null)
            animator.SetTrigger(damageParameter);
    }

    private void OnPlayerDied()
    {
        if (isDead)
            return;

        isDead = true;
        controlsLocked = false;
        rb.gravityScale = defaultGravityScale;
        // Preserve existing floor contacts. A resting body may sleep and never send
        // another collision callback; clearing these delayed a grounded death by 3s.
        // Keep physics enabled so a death at a ledge completes the fall to the floor.
        rb.velocity = new Vector2(0f, Mathf.Min(0f, rb.velocity.y));

        if (animator != null)
            animator.SetTrigger(deathParameter);

        if (gameOverMenu != null)
            StartCoroutine(ShowGameOverAfterDeathAnimation());
        else
            Debug.LogWarning("GameOverMenu is not assigned on the Player.");
    }

    public bool BeginBossGrab(Vector2 holdPosition)
    {
        if (isDead || controlsLocked || rb == null)
            return false;

        controlsLocked = true;
        if (grapple != null && grapple.IsGrappling)
            grapple.StopGrapple();
        isGrounded = false;
        groundContacts.Clear();
        rb.velocity = Vector2.zero;
        rb.gravityScale = 0f;
        rb.position = holdPosition;
        if (animator != null)
            animator.SetTrigger(damageParameter);
        return true;
    }

    public void ReleaseFromBoss(Vector2 launchVelocity, float damage, float momentumSeconds = 0.3f)
    {
        if (!controlsLocked || isDead)
            return;

        rb.gravityScale = defaultGravityScale;
        rb.velocity = launchVelocity;
        controlsLocked = false;
        bossThrowUntil = Time.time + momentumSeconds;
        if (health != null)
            health.TakeDamage(damage);
    }

    public void MoveDuringBossGrab(Vector2 position)
    {
        if (controlsLocked && !isDead && rb)
            rb.MovePosition(position);
    }

    public void ApplyBossKnockback(Vector2 velocity, float momentumSeconds = 0.3f)
    {
        if (isDead || controlsLocked || !rb) return;
        if (grapple && grapple.IsGrappling) grapple.StopGrapple();
        groundContacts.Clear();
        isGrounded = false;
        rb.velocity = velocity;
        bossThrowUntil = Time.time + momentumSeconds;
    }

    public void CancelBossGrab()
    {
        if (!controlsLocked)
            return;

        rb.gravityScale = defaultGravityScale;
        rb.velocity = Vector2.zero;
        controlsLocked = false;
    }

    private IEnumerator ShowGameOverAfterDeathAnimation()
    {
        yield return new WaitForSeconds(deathAnimationDuration);
        // A death over a void or untagged surface must still allow restarting.
        float deadline = Time.time + 3f;
        while (!isGrounded && Time.time < deadline)
            yield return null;
        if (gameOverMenu != null)
            gameOverMenu.ShowMenu();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Ground"))
            return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                // A newly applied jump can still be touching the platform for a few frames.
                // Don't let those contacts immediately cancel the jump animation.
                if (!isDead && Time.time < ignoreGroundUntil && rb.velocity.y > 0.1f)
                    return;

                if (!isDead && !isGrounded && landedOnce && airTime > .12f)
                {
                    Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Land, transform.position);
                    nextStep = Time.time + .2f;
                }
                groundContacts.Add(collision.collider);
                lastGroundedTime = Time.time;
                landedOnce = true; airTime = 0; isGrounded = true;
                if (!isDead && animator != null)
                    animator.SetBool(jumpingParameter, false);
                return;
            }
        }
        groundContacts.Remove(collision.collider);
        isGrounded = groundContacts.Count > 0;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            groundContacts.Remove(collision.collider);
            isGrounded = groundContacts.Count > 0;
        }
    }
}
