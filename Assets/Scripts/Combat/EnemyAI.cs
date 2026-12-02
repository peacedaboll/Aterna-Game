
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    [SerializeField, Min(0f)] private float chaseRange = 6f;
    [SerializeField, Min(0f)] private float attackRange = 1.1f;
    [SerializeField, Min(0.5f)] private float patrolRadius = 2f;
    [SerializeField] private LayerMask groundLayers = 1 << 3;

    [Header("Attack")]
    [SerializeField, Min(0f)] private float damage = 10f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.2f;

    private Rigidbody2D rb;
    private Health playerHealth;
    private Health ownHealth;
    private float nextAttackTime;
    private bool facingRight = true;
    private Collider2D shape, playerShape;
    private Vector2 home;
    private float patrolDirection = 1f;
    private bool chasing;
    private bool attacking;
    private float stunnedUntil;
    private TrainingEnemyAnimation animationView;
    private bool attackInterrupted;
    private int attackGeneration;
    public bool IsWindingUp => attacking && animationView && animationView.State == "Windup";

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ownHealth = GetComponent<Health>();
        shape = GetComponent<Collider2D>();
        home = rb.position;
        animationView = GetComponent<TrainingEnemyAnimation>();
        if (animationView && ownHealth) ownHealth.Damaged += Stagger;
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
        {
            playerHealth = player.GetComponent<Health>();
            playerShape = player.GetComponent<Collider2D>();
        }
    }

    private void FixedUpdate()
    {
        if (ownHealth != null && ownHealth.IsDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }
        if (attacking || Time.time < stunnedUntil) { rb.velocity = new Vector2(0, rb.velocity.y); return; }
        if(animationView)animationView.Pose("Walk");

        bool alive = player && playerHealth && !playerHealth.IsDead;
        Vector2 eye = shape ? (Vector2)shape.bounds.center : rb.position;
        Vector2 target = alive ? (playerShape ? (Vector2)playerShape.bounds.center : (Vector2)player.position) : Vector2.zero;
        float distance = alive ? Vector2.Distance(eye, target) : float.MaxValue;
        bool visible = alive && !Physics2D.Linecast(eye, target, groundLayers);
        bool inReach = visible && (shape && playerShape ?
            shape.Distance(playerShape).distance <= attackRange * .25f &&
            playerShape.bounds.min.y < shape.bounds.max.y + .15f &&
            playerShape.bounds.max.y > shape.bounds.min.y : distance <= attackRange);
        chasing = visible && distance <= chaseRange && Mathf.Abs(player.position.x - home.x) <= patrolRadius + chaseRange;
        if (inReach)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            TryAttack();
            return;
        }

        float goal = chasing ? player.position.x : home.x + patrolDirection * patrolRadius;
        if (!chasing && Mathf.Abs(goal - rb.position.x) <= .25f)
        { patrolDirection = -patrolDirection; goal = home.x + patrolDirection * patrolRadius; }
        float direction = Mathf.Abs(goal - rb.position.x) < .25f ? 0f : Mathf.Sign(goal - rb.position.x);
        if (shape && direction != 0f)
        {
            Bounds bounds = shape.bounds;
            Vector2 foot = new Vector2(bounds.center.x + direction * (bounds.extents.x + .15f), bounds.min.y + .12f);
            bool floor = Physics2D.Raycast(foot, Vector2.down, .5f, groundLayers);
            bool wall = Physics2D.Raycast(bounds.center, Vector2.right * direction, bounds.extents.x + .2f, groundLayers);
            if (!floor || wall) { direction = 0f; if (!chasing) patrolDirection = -patrolDirection; }
        }
        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);

        if (direction > 0f && !facingRight)
            Flip();

        else if (direction < 0f && facingRight)
            Flip();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (chasing || !collision.gameObject.GetComponent<EnemyAI>()) return;
        // Neighbouring patrols turn away instead of pushing one another forever.
        for (int i = 0; i < collision.contactCount; i++)
            if (Mathf.Abs(collision.GetContact(i).normal.x) > .5f)
            { patrolDirection = transform.position.x < collision.transform.position.x ? -1f : 1f; break; }
    }

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;
        StartCoroutine(TelegraphedAttack());
    }

    private IEnumerator TelegraphedAttack()
    {
        int generation=++attackGeneration;attacking=true;attackInterrupted=false;if(animationView)animationView.Pose("Windup");
        yield return new WaitForSeconds(.65f);
        if(generation!=attackGeneration)yield break;
        if(ownHealth&&ownHealth.IsDead){attacking=false;yield break;}
        if(attackInterrupted){attacking=false;yield break;}
        if(animationView)animationView.Pose("Strike");
        Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.CrawlerAttack,transform.position);
        if(playerHealth&&!playerHealth.IsDead&&shape&&playerShape&&shape.Distance(playerShape).distance<=.6f&&
            Mathf.Abs(shape.bounds.center.y-playerShape.bounds.center.y)<1.8f&&CombatVisibility.Clear(shape.bounds.center,playerShape.bounds.center))
            playerHealth.TryTakeDamageFrom(damage,transform.position);
        yield return new WaitForSeconds(.15f);if(generation!=attackGeneration||ownHealth&&ownHealth.IsDead)yield break;if(animationView)animationView.Pose("Recovery");
        yield return new WaitForSeconds(.7f);if(generation==attackGeneration)attacking=false;
    }
    private void Stagger(float value) { stunnedUntil=Time.time+.25f;attackInterrupted=true;attackGeneration++;attacking=false; }
    private void OnDisable(){attackGeneration++;attacking=false;StopAllCoroutines();}
    private void OnDestroy(){if(ownHealth)ownHealth.Damaged-=Stagger;}

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }
}
