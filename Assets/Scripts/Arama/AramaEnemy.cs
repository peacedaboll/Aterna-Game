using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(Collider2D))]
    public sealed class AramaEnemy : MonoBehaviour
    {
        public enum Kind { ThornCrawler, LanternWisp }
        public Kind kind;
        public SpriteRenderer visual;
        public float patrolRadius = 3f;
        public float speed = 1.5f;
        public float detectionRange = 6f;
        public float attackReach = 1.5f;
        public float damage = 1f;
        public float windup = 0.65f;
        public float cooldown = 1.5f;
        public LayerMask groundLayers = 1 << 3;

        private Rigidbody2D body;
        private Collider2D shape;
        private Health ownHealth;
        private Health target;
        private Collider2D targetShape;
        private Vector2 home;
        private Vector3 visualHome;
        private Color normalColor;
        private float direction = 1f;
        private float attackTime;
        private float recovery;
        private bool windingUp;
        private float staggerUntil,attackSide=1;
        private AramaEnemyMotion motion;
        public float WindupProgress=>windingUp?Mathf.Clamp01(1-attackTime/Mathf.Max(.01f,windup)):0;
        public float LastStrikeAt{get;private set;}=-100;
        public float RecoveryRemaining=>recovery;

        public bool IsWindingUp => windingUp;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<Collider2D>();
            ownHealth = GetComponent<Health>();
            motion=GetComponent<AramaEnemyMotion>();ownHealth.Damaged+=Stagger;
            home = body.position;
            if (visual) { normalColor = visual.color; visualHome = visual.transform.localPosition; }
        }

        private void Start()
        {
            foreach (var candidate in GameObject.FindGameObjectsWithTag("Player"))
                if (candidate.scene == gameObject.scene)
                { target = candidate.GetComponent<Health>(); targetShape = candidate.GetComponent<Collider2D>(); break; }
        }

        private void FixedUpdate()
        {
            if (ownHealth.IsDead) { body.velocity = Vector2.zero; return; }
            if(Time.time<staggerUntil){Stop();return;}
            recovery = Mathf.Max(0f, recovery - Time.fixedDeltaTime);
            bool alive = target && !target.IsDead;
            Vector2 targetCenter = alive ? (targetShape ? (Vector2)targetShape.bounds.center : (Vector2)target.transform.position) : Vector2.zero;
            Vector2 eyePosition = shape.bounds.center;
            float distance = alive ? Vector2.Distance(eyePosition, targetCenter) : float.MaxValue;
            bool protectedTarget=alive&&AramaSanctuaryZone.Contains(targetCenter);
            bool visible = alive && !protectedTarget && !Physics2D.Linecast(eyePosition, targetCenter, groundLayers);
            if(protectedTarget)windingUp=false;
            // A crawler's low torso cannot reach the player's centre before their
            // solid colliders touch. Measure the actual gap, with vertical overlap.
            bool inReach = alive && (kind == Kind.ThornCrawler && targetShape ?
                shape.Distance(targetShape).distance <= attackReach * .25f &&
                targetShape.bounds.min.y < shape.bounds.max.y + .15f &&
                targetShape.bounds.max.y > shape.bounds.min.y : distance <= attackReach);

            if (windingUp)
            {
                Stop();
                attackTime -= Time.fixedDeltaTime;
                if (attackTime <= 0f)
                {
                    LastStrikeAt=Time.time;
                    if (alive && visible && inReach && (targetCenter.x-eyePosition.x)*attackSide>=-.15f) target.TryTakeDamageFrom(damage,transform.position);
                    windingUp = false;
                    recovery = cooldown;
                }
                return;
            }
            if (visible && inReach && recovery <= 0f)
            { windingUp = true; attackTime = windup;attackSide=targetCenter.x<eyePosition.x?-1:1;if(visual)visual.flipX=attackSide<0; Aterna.Audio.AternaAudio.At(kind == Kind.LanternWisp ? Aterna.Audio.SoundCue.WispAttack : Aterna.Audio.SoundCue.CrawlerAttack, transform.position); Stop(); return; }

            bool chasing = visible && distance < detectionRange &&
                Mathf.Abs(target.transform.position.x - home.x) < patrolRadius + detectionRange;
            float goal = chasing ? target.transform.position.x : home.x + direction * patrolRadius;
            // Turn at the same threshold used to stop. A smaller turn threshold
            // leaves the patrol stranded just outside it forever.
            if (!chasing && Mathf.Abs(body.position.x - goal) <= 0.25f)
            { direction = -direction; goal = home.x + direction * patrolRadius; }
            float move = Mathf.Abs(goal - body.position.x) < .25f ? 0f : Mathf.Sign(goal - body.position.x);
            if (visible && inReach) move = 0f;
            if(move!=0&&AramaSanctuaryZone.Contains(body.position+Vector2.right*move*1.4f,.7f)){direction=-direction;move=0;}
            if(move!=0&&AramaSanctuaryZone.Contains(eyePosition+Vector2.right*move*(shape.bounds.extents.x+.2f))){move=0;direction=-direction;}

            if (kind == Kind.ThornCrawler)
            {
                Bounds bounds = shape.bounds;
                Vector2 foot = new Vector2(bounds.center.x + move * (bounds.extents.x + 0.15f), bounds.min.y + 0.12f);
                bool floor = Physics2D.Raycast(foot, Vector2.down, 0.5f, groundLayers);
                bool wall = Physics2D.Raycast(bounds.center, Vector2.right * move, bounds.extents.x + 0.2f, groundLayers);
                if (move != 0f && (!floor || wall)) { move = 0f; if (!chasing) direction = -direction; }
                body.velocity = new Vector2(move * speed, body.velocity.y);
            }
            else
            {
                float goalY = chasing ? Mathf.Clamp(target.transform.position.y + 0.5f, home.y - 2f, home.y + 2f) : home.y;
                Vector2 destination = new Vector2(body.position.x + move * speed * Time.fixedDeltaTime,
                    Mathf.MoveTowards(body.position.y, goalY, speed * Time.fixedDeltaTime));
                if (!Physics2D.Linecast(body.position, destination, groundLayers)) body.MovePosition(destination);
            }
            if (visual && move != 0f) visual.flipX = move < 0f;
        }

        private void Stop()
        {
            body.velocity = new Vector2(0f, kind == Kind.ThornCrawler ? body.velocity.y : 0f);
        }

        private void Update()
        {
            if(motion&&motion.enabled)return;
            if (!visual) return;
            visual.color = windingUp ? Color.Lerp(normalColor, new Color(1f, 0.55f, 0.12f), 0.65f) : normalColor;
            float bob = kind == Kind.LanternWisp ? Mathf.Sin(Time.time * 3f) * 0.12f :
                Mathf.Sin(Time.time * 10f) * Mathf.Min(Mathf.Abs(body.velocity.x), 1f) * 0.025f;
            visual.transform.localPosition = visualHome + Vector3.up * bob;
        }
        void Stagger(float amount){staggerUntil=Time.time+.16f;if(windingUp){windingUp=false;recovery=Mathf.Max(recovery,.4f);}}
        void OnDestroy(){if(ownHealth)ownHealth.Damaged-=Stagger;}
    }
}
