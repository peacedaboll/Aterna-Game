using System.Collections;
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
    private Collider2D playerCollider;
    private bool isGrounded;
    private bool isFacingRight = true;
    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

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
        if (isDead)
            return;

        HandleMovement();
        HandleJump();
    }

    private void HandleMovement()
    {
        float moveInput = Input.GetAxisRaw("Horizontal");
        rb.velocity = new Vector2(moveInput * moveSpeed, rb.velocity.y);

        if (animator != null)
        {
            animator.SetBool(
                runningParameter,
                Mathf.Abs(moveInput) > 0.01f && isGrounded
            );
        }

        if (Mathf.Abs(moveInput) > 0.01f)
            Flip(moveInput);
    }

    private void HandleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            isGrounded = false;

            if (animator != null)
            {
                animator.SetBool(runningParameter, false);
                animator.SetBool(jumpingParameter, true);
            }
        }
    }

    private void Flip(float moveInput)
    {
        if ((moveInput > 0f && !isFacingRight) ||
            (moveInput < 0f && isFacingRight))
        {
            isFacingRight = !isFacingRight;
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
        }
    }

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
        rb.velocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (playerCollider != null)
            playerCollider.enabled = false;

        if (animator != null)
            animator.SetTrigger(deathParameter);

        if (gameOverMenu != null)
            StartCoroutine(ShowGameOverAfterDeathAnimation());
        else
            Debug.LogWarning("GameOverMenu is not assigned on the Player.");
    }

    private IEnumerator ShowGameOverAfterDeathAnimation()
    {
        yield return new WaitForSeconds(deathAnimationDuration);
        if (gameOverMenu != null)
            gameOverMenu.ShowMenu();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead || !collision.gameObject.CompareTag("Ground"))
            return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                if (animator != null)
                    animator.SetBool(jumpingParameter, false);
                return;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            isGrounded = false;
    }
}
