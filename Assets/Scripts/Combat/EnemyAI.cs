
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    [SerializeField, Min(0f)] private float chaseRange = 6f;
    [SerializeField, Min(0f)] private float attackRange = 1.1f;

    [Header("Attack")]
    [SerializeField, Min(0f)] private float damage = 10f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.2f;

    private Rigidbody2D rb;
    private Health playerHealth;
    private Health ownHealth;
    private float nextAttackTime;
    private bool facingRight = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ownHealth = GetComponent<Health>();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
            playerHealth = player.GetComponent<Health>();
    }

    private void FixedUpdate()
    {
        if (ownHealth != null && ownHealth.IsDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > chaseRange || distance <= attackRange)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);

            if (distance <= attackRange)
                TryAttack();

            return;
        }

        float direction = Mathf.Sign(player.position.x - transform.position.x);

        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);

        if (direction > 0f && !facingRight)
            Flip();

        else if (direction < 0f && facingRight)
            Flip();
    }

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;
        playerHealth.TakeDamage(damage);
    }

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }
}
